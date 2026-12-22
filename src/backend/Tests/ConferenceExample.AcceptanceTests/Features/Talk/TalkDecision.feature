Feature: Talk Decision

  The speaker sees what the conference decided about a submitted talk, and when and where an
  accepted talk takes place, without asking the organizer. When the organizer rejects a talk they
  can give a reason, which the speaker sees as well.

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

  Scenario: A co-speaker sees the decision in the list of talks like the owner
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
    Then the list of the other speaker's talks eventually shows the talk "Introduction to DDD" as Accepted at "Test Conference"

  Scenario: A co-speaker sees the time, the room and the rejection reason of the talk
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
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
    And the organizer schedules the talk in the room "Main Hall"
    Then the other speaker eventually sees the submission with the time slot and the room "Main Hall"
    When the organizer rejects the talk with the reason "The topic does not fit our audience."
    Then the other speaker eventually sees the submission as Rejected with the reason "The topic does not fit our audience."

  Scenario: A speaker who is not on the talk cannot read its submissions
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the other speaker tries to read the submissions of the talk
    Then the talk request is rejected with status 404
    And the list of the other speaker's talks does not show the talk "Introduction to DDD"

  Scenario: The speaker sees the organizer's reason for a rejection
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rejects the talk with the reason "The topic does not fit our audience."
    Then the submission eventually has the status Rejected with the reason "The topic does not fit our audience."
    And the conference talks eventually show the talk "Introduction to DDD" as Rejected with the reason "The topic does not fit our audience."

  Scenario: A rejection does not need a reason
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rejects the talk
    Then the submission eventually has the status Rejected without a reason
    And the conference talks eventually show the talk "Introduction to DDD" as Rejected without a reason

  Scenario: Accepting a rejected talk takes the reason back
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rejects the talk with the reason "The topic does not fit our audience."
    Then the submission eventually has the status Rejected with the reason "The topic does not fit our audience."
    When the organizer accepts the talk
    Then the submission eventually has the status Accepted without a reason
    And the conference talks eventually show the talk "Introduction to DDD" as Accepted without a reason

  Scenario: A second rejection replaces the reason of the first
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rejects the talk with the reason "Too similar to another talk."
    Then the submission eventually has the status Rejected with the reason "Too similar to another talk."
    When the organizer accepts the talk
    And the organizer rejects the talk with the reason "No room left in the program."
    Then the submission eventually has the status Rejected with the reason "No room left in the program."
    And the conference talks eventually show the talk "Introduction to DDD" as Rejected with the reason "No room left in the program."

  Scenario: White space around the reason is dropped
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rejects the talk with the reason "   Not a fit.   "
    Then the submission eventually has the status Rejected with the reason "Not a fit."

  Scenario: A reason of nothing but white space counts as no reason
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rejects the talk with the reason "    "
    Then the submission eventually has the status Rejected without a reason

  Scenario: A reason of 1000 characters is accepted
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rejects the talk with a reason of 1000 characters
    Then the submission eventually has the status Rejected with a reason of 1000 characters

  Scenario: A reason of more than 1000 characters is refused
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer tries to reject the talk with a reason of 1001 characters
    Then the conference request fails with status 400
    And the conference talks eventually show the talk "Introduction to DDD" as Submitted without a reason

  Scenario: Another organizer cannot reject a talk of the conference
    Given an organizer is registered
    And a conference exists
    And another organizer is registered
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the other organizer tries to reject the talk with the reason "Not a fit."
    Then the conference request fails with status 404
    And the conference talks eventually show the talk "Introduction to DDD" as Submitted without a reason
