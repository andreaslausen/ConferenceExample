Feature: Talk in a Published Program

  A published program shows a talk as the conference accepted it, and the conference does not
  follow later edits. So once the conference has published its program, the speaker can neither
  change nor delete a talk in it. A talk the conference rejected, or accepted without having
  published a program yet, stays entirely in the speaker's hands.

  Background:
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile

  Scenario: The speaker cannot delete a talk that is in a published program
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    Then the talk is eventually part of a published program
    When the speaker deletes the talk
    Then the talk request is rejected with status 409
    And the talk request is refused because it is part of a published program
    And the refusal carries the error code "talk-in-published-program"
    And the talk is stored titled "Introduction to DDD" with abstract "An overview of Domain-Driven Design"
    And the public program lists the talk "Introduction to DDD" by "Jane Doe" without co-speakers

  Scenario: The speaker cannot change a talk that is in a published program
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    Then the talk is eventually part of a published program
    When the speaker tries to rename the talk to "Something Else"
    Then the talk request is rejected with status 409
    And the talk request is refused because it is part of a published program
    And the refusal carries the error code "talk-in-published-program"
    And the talk is stored titled "Introduction to DDD" with abstract "An overview of Domain-Driven Design"

  Scenario: The speaker can still change a talk the conference accepted before it published the program
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    Then the submission eventually has status Accepted
    When the speaker renames the talk to "Domain-Driven Design in Practice"
    Then the talk is stored titled "Domain-Driven Design in Practice" with abstract "An overview of Domain-Driven Design"

  Scenario: The speaker can still delete a talk the conference rejected although it published its program
    Given the speaker has a talk titled "Rejected Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rejects the talk
    Then the submission eventually has status Rejected
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    Then the talk is eventually part of a published program
    When the speaker deletes the talk titled "Rejected Talk"
    Then the talk request succeeds with status 204

  Scenario: The speaker can still delete a talk the organizer first accepted and then rejected
    Given the speaker has a talk titled "Changed Mind"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    Then the submission eventually has status Accepted
    When the organizer rejects the talk
    Then the submission eventually has status Rejected
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    Then the talk is eventually part of a published program
    When the speaker deletes the talk titled "Changed Mind"
    Then the talk request succeeds with status 204
