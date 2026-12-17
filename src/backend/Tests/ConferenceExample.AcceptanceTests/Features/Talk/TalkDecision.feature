Feature: Talk Decision

  The speaker sees what the conference decided about a submitted talk, and when and where an
  accepted talk takes place, without asking the organizer.

  Scenario: The speaker sees the acceptance in the list of talks
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    Then the list of the speaker's talks eventually shows the talk "Introduction to DDD" as Accepted at "Test Conference"

  Scenario: The speaker sees the rejection in the list of talks
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rejects the talk
    Then the list of the speaker's talks eventually shows the talk "Introduction to DDD" as Rejected at "Test Conference"

  Scenario: The speaker sees the organizer's changed mind
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    Then the list of the speaker's talks eventually shows the talk "Introduction to DDD" as Accepted at "Test Conference"
    When the organizer rejects the talk
    Then the list of the speaker's talks eventually shows the talk "Introduction to DDD" as Rejected at "Test Conference"
    When the organizer accepts the talk
    Then the list of the speaker's talks eventually shows the talk "Introduction to DDD" as Accepted at "Test Conference"

  Scenario: The speaker sees when and where an accepted talk takes place
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the submission has no time and room yet
    When the organizer accepts the talk
    And the organizer schedules the talk in the room "Main Hall"
    Then the submission eventually shows the time slot and the room "Main Hall"
    And the list of the speaker's talks eventually shows the talk "Introduction to DDD" as Accepted at "Test Conference"

  Scenario: A co-speaker does not see the submissions of the talk in the list
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has added the other speaker as co-speaker
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the list of the other speaker's talks shows the talk "Introduction to DDD" without submissions
