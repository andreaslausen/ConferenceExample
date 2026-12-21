Feature: Talk Notifications

  A speaker is told what is new on their talks: a decision of the organizer (with the reason for a
  rejection) and changes of the schedule since the speaker last looked at the talk. Looking at the
  list of talks or at one talk marks what is shown as seen. The owner and each co-speaker have
  their own state. There is no e-mail; the speaker finds the news in the app.

  Scenario: A speaker without a profile has nothing new
    Given a speaker is registered
    Then the speaker without a profile has no news, no talks and no invitations

  Scenario: A decision is new until the speaker has seen it
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the speaker has 0 new notifications
    When the organizer accepts the talk
    Then the speaker eventually has 1 new notification
    And the submission document records the decision as new
    When the speaker opens the list of their talks
    Then the opened list shows the new decision
    And the speaker eventually has 0 new notifications
    And the database remembers that the speaker has seen the talk
    When the speaker opens the list of their talks
    Then the opened list shows nothing new

  Scenario: A rejection with a reason is new until the speaker has read the talk
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rejects the talk with the reason "The topic does not fit our audience."
    Then the speaker eventually has 1 new notification
    When the speaker opens the talk
    Then the opened talk shows the new decision with the reason "The topic does not fit our audience."
    And the speaker eventually has 0 new notifications
    When the speaker opens the talk
    Then the opened talk shows nothing new

  Scenario: A change of the schedule is new again
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    Then the speaker eventually has 1 new notification
    When the speaker opens the list of their talks
    Then the speaker eventually has 0 new notifications
    When the organizer schedules the talk in the room "Main Hall"
    Then the speaker eventually has 1 new notification
    And the submission document records the schedule as new
    When the speaker opens the talk
    Then the opened talk shows the new schedule
    And the speaker eventually has 0 new notifications
    When the organizer unschedules the talk
    Then the speaker eventually has 1 new notification

  Scenario: A decision and a schedule on one submission count once
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer schedules the talk in the room "Main Hall"
    Then the submission eventually shows the time slot and the room "Main Hall"
    And the speaker eventually has 1 new notification

  Scenario: Looking at one talk leaves the news of the other talks
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    Then the speaker eventually has 1 new notification
    Given the speaker has a talk titled "Event Sourcing in Practice"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    Then the speaker eventually has 2 new notifications
    When the speaker opens the talk
    Then the speaker eventually has 1 new notification

  Scenario: The owner and a co-speaker are told separately
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    And the other speaker has accepted the invitation
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    Then the speaker eventually has 1 new notification
    And the other speaker eventually has 1 new notification
    When the speaker opens the list of their talks
    Then the speaker eventually has 0 new notifications
    And the other speaker has 1 new notification
    When the other speaker opens the talk
    Then the opened talk shows the new decision
    And the other speaker eventually has 0 new notifications

  Scenario: A speaker who is not on the talk is told nothing about it
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    Then the speaker eventually has 1 new notification
    And the other speaker has 0 new notifications

  Scenario: Marking a talk of another speaker as seen records nothing
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the other speaker marks the talk as seen
    Then the talk request succeeds with status 204
    And the talk's event stream records no look at it

  Scenario: A submission that is merely received is no news
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the speaker has 0 new notifications
    And the submission document records nothing as new

  Scenario: At most 100 talks can be marked as seen at once
    Given a speaker is registered
    And the speaker has a profile
    When the speaker marks 101 talks as seen
    Then the talk request is rejected with status 400
    When the speaker marks 100 talks as seen
    Then the talk request succeeds with status 204

  Scenario: Only speakers have notifications
    Given an organizer is registered
    When the organizer asks for the new notifications
    Then the talk request is rejected with status 403
