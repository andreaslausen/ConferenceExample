Feature: Reliable event delivery

  An event that is committed to an event store is delivered to its subscribers at least once —
  even if the process stops after the commit and before anything was delivered (transactional
  outbox). Subscribers can therefore see an event more than once and must cope with that.

  Scenario: Events committed while delivery is down are delivered after a restart
    Given a speaker is registered
    And event delivery is down
    When the speaker creates a profile named "Jane" "Doe"
    Then 1 event is waiting for delivery in the outbox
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
    And the outbox holds 1 "TalkSubmissionRejectedEvent" event
    And the submission eventually has status Failed
