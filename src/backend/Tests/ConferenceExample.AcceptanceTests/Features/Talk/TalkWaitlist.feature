Feature: Talk Waitlist

  Besides accepting and rejecting, the organizer can put a submission on the waiting list. The
  speaker sees it as Waitlisted. A waitlisted talk is not part of the program and cannot be
  planned; the organizer can still accept or reject it until the program is published, and from
  then on the waiting list is locked like the other decisions.

  Scenario: The speaker sees that the talk is on the waiting list
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer puts the talk on the waiting list
    Then the submission eventually has status Waitlisted
    And the list of the speaker's talks eventually shows the talk "Introduction to DDD" as Waitlisted at "Test Conference"
    And the conference talks eventually show the talk "Introduction to DDD" as Waitlisted without a reason

  Scenario: A co-speaker sees the waiting list like the owner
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
    When the organizer puts the talk on the waiting list
    Then the list of the other speaker's talks eventually shows the talk "Introduction to DDD" as Waitlisted at "Test Conference"

  Scenario: A talk on the waiting list can be accepted later
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer puts the talk on the waiting list
    Then the submission eventually has status Waitlisted
    When the organizer accepts the talk
    Then the submission eventually has status Accepted
    And the conference talks eventually show the talk "Introduction to DDD" as Accepted without a reason

  Scenario: A talk on the waiting list can be rejected later
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer puts the talk on the waiting list
    Then the submission eventually has status Waitlisted
    When the organizer rejects the talk with the reason "No room left in the program."
    Then the submission eventually has the status Rejected with the reason "No room left in the program."

  Scenario: An accepted talk can be moved to the waiting list
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    Then the submission eventually has status Accepted
    When the organizer puts the talk on the waiting list
    Then the submission eventually has status Waitlisted

  Scenario: Putting a rejected talk on the waiting list takes the reason back
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rejects the talk with the reason "Too similar to another talk."
    Then the submission eventually has the status Rejected with the reason "Too similar to another talk."
    When the organizer puts the talk on the waiting list
    Then the submission eventually has the status Waitlisted without a reason
    And the conference talks eventually show the talk "Introduction to DDD" as Waitlisted without a reason

  Scenario: The waiting list is news to the speaker
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the speaker has 0 new notifications
    When the organizer puts the talk on the waiting list
    Then the speaker eventually has 1 new notification
    And the submission document records the decision as new
    When the speaker opens the talk
    Then the opened talk shows the new decision
    And the speaker eventually has 0 new notifications

  Scenario: A talk on the waiting list cannot be scheduled
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer puts the talk on the waiting list
    And the organizer tries to schedule the talk from "2099-05-18T09:00:00Z" to "2099-05-18T09:30:00Z"
    Then the conference request fails with status 409
    And the conference schedule eventually shows the talk "Introduction to DDD" as Waitlisted

  Scenario: A talk on the waiting list is not part of the published program
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And the organizer has added the room "Workshop Room" to the conference
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    Given the speaker has a talk titled "Waitlisted Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Workshop Room"
    And the organizer puts the talk on the waiting list
    And the organizer publishes the program
    Then the public program lists the talk "Introduction to DDD" by "Jane Doe" without co-speakers
    And the public program does not list the talk "Waitlisted Talk"
    And the conference schedule eventually shows the talk "Waitlisted Talk" as Waitlisted

  Scenario: The program cannot be published when only talks on the waiting list are left
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer puts the talk on the waiting list
    And the organizer tries to publish the program
    Then the conference request fails with status 409
    And the conference request is refused because no talk is accepted

  Scenario: The waiting list is locked once the program is published
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    Given the speaker has a talk titled "Waitlisted Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer puts the talk on the waiting list
    Then the submission eventually has status Waitlisted
    When the organizer publishes the program
    And the organizer tries to put the talk on the waiting list
    Then the conference request fails with status 409
    And the conference request is refused because the program has been published
    When the organizer tries to accept the talk
    Then the conference request fails with status 409
    And the conference request is refused because the program has been published
    And the conference schedule eventually shows the talk "Waitlisted Talk" as Waitlisted

  Scenario: An accepted talk of the published program cannot be moved to the waiting list
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    And the organizer tries to put the talk on the waiting list
    Then the conference request fails with status 409
    And the conference request is refused because the program has been published
    And the public program lists the talk "Introduction to DDD" by "Jane Doe" without co-speakers

  Scenario: A submission on the waiting list can be withdrawn
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer puts the talk on the waiting list
    Then the submission eventually has status Waitlisted
    When the speaker withdraws the submission
    Then the withdrawal is accepted with status 202
    And the submission is eventually withdrawn
    And the conference eventually no longer has the talk

  Scenario: Another organizer cannot put a talk of the conference on the waiting list
    Given an organizer is registered
    And a conference exists
    And another organizer is registered
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the other organizer tries to put the talk on the waiting list
    Then the conference request fails with status 404
    And the conference talks eventually show the talk "Introduction to DDD" as Submitted without a reason

  Scenario: A speaker cannot put a talk on the waiting list
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the speaker tries to put the talk on the waiting list
    Then the conference request fails with status 403

  Scenario: A talk that is not part of the conference cannot be put on the waiting list
    Given an organizer is registered
    And a conference exists
    When the organizer tries to put a talk that is not part of the conference on the waiting list
    Then the conference request fails with status 404

  Scenario: The organizer filters the submissions by the waiting list
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    Given the speaker has a talk titled "Waitlisted Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer puts the talk on the waiting list
    Then the organizer eventually sees the conference talks with the status Waitlisted listing "Waitlisted Talk"
    And the organizer eventually sees the conference talks with the status Submitted listing "Introduction to DDD"
