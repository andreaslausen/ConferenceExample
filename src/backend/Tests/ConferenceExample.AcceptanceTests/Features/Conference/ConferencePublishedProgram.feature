Feature: Published Program

  Once the organizer has published the program, visitors rely on it, and publishing cannot be
  undone. From then on the conference refuses every change that would make the program differ
  from what was published: deciding on talks again, moving talks in the schedule or taking them
  out, removing rooms they are scheduled in, editing rooms, and changing the name, dates, venue and
  call details of the conference.

  Background:
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And the organizer has added the room "Workshop Room" to the conference
    And a speaker is registered
    And the speaker has a profile

  Scenario: An accepted talk cannot be rejected after the program was published
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    And the organizer tries to reject the talk
    Then the conference request fails with status 409
    And the conference request is refused because the program has been published
    And the talk "Introduction to DDD" is in the schedule from "2099-05-18T09:00:00Z" to "2099-05-18T09:30:00Z" in the room "Main Hall"
    And the public program lists the talk "Introduction to DDD" by "Jane Doe" without co-speakers

  Scenario: A rejected talk cannot be accepted after the program was published
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    Given the speaker has a talk titled "Rejected Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rejects the talk
    And the organizer publishes the program
    And the organizer tries to accept the talk
    Then the conference request fails with status 409
    And the conference request is refused because the program has been published
    And the conference schedule eventually shows the talk "Rejected Talk" as Rejected
    And the public program does not list the talk "Rejected Talk"

  Scenario: A talk cannot be moved to another time or room after the program was published
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    And the organizer tries to schedule the talk from "2099-05-19T10:00:00Z" to "2099-05-19T10:30:00Z" in the room "Workshop Room"
    Then the conference request fails with status 409
    And the conference request is refused because the program has been published
    When the organizer tries to assign the talk to the room "Workshop Room"
    Then the conference request fails with status 409
    And the talk "Introduction to DDD" is in the schedule from "2099-05-18T09:00:00Z" to "2099-05-18T09:30:00Z" in the room "Main Hall"

  Scenario: A talk cannot be taken out of the schedule after the program was published
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    And the organizer tries to unschedule the talk
    Then the conference request fails with status 409
    And the conference request is refused because the program has been published
    And the talk "Introduction to DDD" is in the schedule from "2099-05-18T09:00:00Z" to "2099-05-18T09:30:00Z" in the room "Main Hall"
    And the public program lists the talk "Introduction to DDD" by "Jane Doe" without co-speakers

  Scenario: A room a talk is scheduled in cannot be removed after the program was published
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    And the organizer removes the room "Main Hall" from the conference
    Then the conference request fails with status 409
    And the conference request is refused because the room is used by scheduled talks
    And the conference has the rooms "Main Hall, Workshop Room"
    And the public program lists the talk "Introduction to DDD" by "Jane Doe" without co-speakers

  Scenario: A room no talk is scheduled in can still be removed after the program was published
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    And the organizer removes the room "Workshop Room" from the conference
    Then the room is removed with status 204
    And the conference has the rooms "Main Hall"

  Scenario: A room cannot be changed after the program was published
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    And the organizer changes the room "Workshop Room" to the name "Lab" and a capacity of 20
    Then the conference request fails with status 409
    And the conference request is refused because the program has been published
    When the organizer changes the room "Main Hall" to the name "Main Hall" and a capacity of 500
    Then the conference request fails with status 409
    And the conference request is refused because the program has been published
    And the conference has the rooms "Main Hall, Workshop Room"
    And the conference has the room "Main Hall" without a capacity

  Scenario: The conference cannot be corrected after the program was published
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    And the organizer renames the conference to "Corrected Conference"
    Then the conference request fails with status 409
    And the conference request is refused because the program has been published
    When the organizer corrects the conference to the name "Corrected Conference"
    Then the conference request fails with status 409
    And the conference request is refused because the program has been published
    And the conference details eventually show "Test Conference" at the venue "Test Location" in "Test City" from "2099-05-18T00:00:00Z" to "2099-05-19T00:00:00Z"
