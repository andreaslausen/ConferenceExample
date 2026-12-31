Feature: Reliable event delivery

  An event that is committed to an event store is delivered to its subscribers at least once —
  even if the process stops after the commit and before anything was delivered (transactional
  outbox). The same holds for the integration events one bounded context sends the others, which
  are stored together with the events they follow from and are kept for good. Subscribers can
  therefore see an event more than once and must cope with that.

  Scenario: Events committed while delivery is down are delivered after a restart
    Given a speaker is registered
    And event delivery is down
    When the speaker creates a profile named "Jane" "Doe"
    Then 1 event is waiting for delivery in the outbox
    And 1 integration event is waiting for delivery
    And the speaker cannot read their profile yet
    When event delivery is restarted
    Then the profile is stored for "Jane" "Doe"
    And no events are waiting for delivery in the outbox

  Scenario: Events of one aggregate are delivered in the order they were written
    Given an organizer is registered
    And event delivery is down
    And a conference exists
    When event delivery is restarted
    And the organizer requests the conference details
    Then the conference details eventually show the conference "Test Conference" at "Test Location" with status CallForSpeakers and 1 talk type

  Scenario: A failed delivery is retried instead of being lost
    Given a speaker is registered
    And the next delivery of a speaker profile event fails
    When the speaker creates a profile named "Jane" "Doe"
    Then the delivery of the event is retried
    And the profile is stored for "Jane" "Doe"
    And no events are waiting for delivery in the outbox

  Scenario: A context that cannot take a message does not hold up the context that sent it
    Given a speaker is registered
    And every delivery of a speaker profile to other contexts fails
    When the speaker creates a profile named "Jane" "Doe"
    Then the delivery of the speaker profile to other contexts is retried
    And the profile is stored for "Jane" "Doe"
    When the other contexts can receive speaker profiles again
    Then no events are waiting for delivery in the outbox

  Scenario: A context rebuilds its copy from the integration events that were kept
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the submission shows the conference name "Test Conference"
    When the Talk context loses its copy of the conferences
    And every integration event is delivered again
    Then no events are waiting for delivery in the outbox
    And the submission shows the conference name "Test Conference"

  Scenario: Delivering all events again leaves the projections as they were
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the speaker renames their profile to "Janet" "Doe"
    Then the profile is stored for "Janet" "Doe"
    When every event is delivered again
    Then no events are waiting for delivery in the outbox
    And the profile is stored for "Janet" "Doe"
    And the submission eventually has status Submitted
    And the conference has the talk with the speaker name "Jane Doe"
    And the talk has 1 submission

  Scenario: A refused submission is reported to the speaker only once, however often it is delivered
    Given a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to a nonexistent conference
    Then the submission eventually has status Failed
    When every event is delivered again
    Then no events are waiting for delivery in the outbox
    And the integration event log holds 1 "conference.submission-rejected.v1" event
    And the submission eventually has status Failed

  Scenario: An event that keeps failing does not hold up the events of other aggregates
    Given a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And every delivery of a talk title change fails
    When the speaker renames the talk 101 times one after another
    And the speaker creates a talk titled "Event Sourcing" with abstract "Storing what happened"
    Then the talk is stored titled "Event Sourcing" with abstract "Storing what happened"

  Scenario: The conference's answer waits for the projection of a talk that is submitted again
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the speaker withdraws the submission
    Then the submission is eventually withdrawn
    Given the next projection of a new submission fails
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the talk has 1 submission

  Scenario: A refused submission stays refused when it is delivered again after the call has opened
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Failed
    When the organizer opens the call for speakers
    And every event is delivered again
    Then no events are waiting for delivery in the outbox
    And the integration event log holds 0 "conference.submission-registered.v1" events
    And the submission eventually has status Failed

  Scenario: A second submission to a conference that does not exist is refused as well
    Given a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to a nonexistent conference
    Then the submission eventually has status Failed
    When the speaker withdraws the submission
    Then the submission is eventually withdrawn
    When the speaker submits the talk to the same nonexistent conference again
    Then the submission is accepted with status 202
    And the failed submission eventually has the reason code ConferenceNotFound
    And the integration event log holds 2 "conference.submission-rejected.v1" events

  Scenario: A submission is not shown to the organizer before the speaker is known
    Given an organizer is registered
    And a conference exists
    And the Conference context cannot store speaker profiles
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk before the Conference context knows every speaker
    Then the submission eventually has status Submitted
    And the conference does not have the talk yet
    When the Conference context can store speaker profiles again
    Then the conference has the talk with the speaker name "Jane Doe"

  Scenario: A submission is not shown to the organizer before the co-speaker is known
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the Conference context knows the speaker
    And the Conference context cannot store speaker profiles
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    And the other speaker has accepted the invitation
    When the speaker submits the talk before the Conference context knows every speaker
    Then the submission eventually has status Submitted
    And the conference does not have the talk yet
    When the Conference context can store speaker profiles again
    Then the conference has the talk with the co-speaker "John Smith" and biography "Another speaker biography."

