Feature: Conference Scheduling

  An organizer places accepted talks in the schedule. The conference takes place on 18 and
  19 May 2027 and offers a "Session" talk type of 30 minutes. It refuses plans that cannot work:
  a room hosting two talks at once, times outside the conference days or too short for the talk,
  and talks that were not accepted. It also takes a talk out of the schedule again.

  Background:
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And the organizer has added the room "Workshop Room" to the conference
    And a speaker is registered
    And the speaker has a profile

  Scenario: A room cannot host two talks at the same time
    Given the speaker has a talk titled "First Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer schedules the talk from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z" in the room "Main Hall"
    Given the speaker has a talk titled "Second Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer tries to schedule the talk from "2027-05-18T09:15:00Z" to "2027-05-18T09:45:00Z" in the room "Main Hall"
    Then the conference request fails with status 409
    And the talk "Second Talk" is not in the schedule yet
    And the talk "First Talk" is in the schedule from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z" in the room "Main Hall"

  Scenario: Two talks can run at the same time in different rooms and one after the other in the same room
    Given the speaker has a talk titled "First Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer schedules the talk from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z" in the room "Main Hall"
    Given the speaker has a talk titled "Second Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer schedules the talk from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z" in the room "Workshop Room"
    Given the speaker has a talk titled "Third Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer schedules the talk from "2027-05-18T09:30:00Z" to "2027-05-18T10:00:00Z" in the room "Main Hall"
    Then the talk "Second Talk" is in the schedule from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z" in the room "Workshop Room"
    And the talk "Third Talk" is in the schedule from "2027-05-18T09:30:00Z" to "2027-05-18T10:00:00Z" in the room "Main Hall"

  Scenario: A talk moves to the time and room another talk is leaving
    Given the speaker has a talk titled "First Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer schedules the talk from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z" in the room "Main Hall"
    Given the speaker has a talk titled "Second Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer schedules the talk from "2027-05-18T10:00:00Z" to "2027-05-18T10:30:00Z" in the room "Main Hall"
    When the organizer moves the talk to "2027-05-18T09:00:00Z" - "2027-05-18T09:30:00Z" in the room "Workshop Room"
    Then the talk "Second Talk" is in the schedule from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z" in the room "Workshop Room"
    And the talk "First Talk" is in the schedule from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z" in the room "Main Hall"

  Scenario: A talk cannot be scheduled on a day the conference does not take place
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer tries to schedule the talk from "2027-06-01T09:00:00Z" to "2027-06-01T09:30:00Z"
    Then the conference request fails with status 409
    And the talk "Introduction to DDD" is not in the schedule yet

  Scenario: A talk can be scheduled on the last day of the conference
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer schedules the talk from "2027-05-19T09:00:00Z" to "2027-05-19T09:30:00Z" in the room "Main Hall"
    Then the talk "Introduction to DDD" is in the schedule from "2027-05-19T09:00:00Z" to "2027-05-19T09:30:00Z" in the room "Main Hall"

  Scenario: A time slot shorter than the talk type is refused
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer tries to schedule the talk from "2027-05-18T09:00:00Z" to "2027-05-18T09:10:00Z"
    Then the conference request fails with status 409
    And the talk "Introduction to DDD" is not in the schedule yet

  Scenario: A talk that was rejected cannot be scheduled
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rejects the talk
    And the organizer tries to schedule the talk from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z"
    Then the conference request fails with status 409

  Scenario: A talk that has not been decided on cannot be scheduled
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer tries to schedule the talk from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z"
    Then the conference request fails with status 409

  Scenario: A talk needs a time slot before it can be assigned to a room
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer tries to assign the talk to the room "Main Hall"
    Then the conference request fails with status 409
    And the talk "Introduction to DDD" is not in the schedule yet

  Scenario: A talk cannot be assigned to a room another talk occupies at that time
    Given the speaker has a talk titled "First Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer schedules the talk from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z" in the room "Main Hall"
    Given the speaker has a talk titled "Second Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer schedules the talk from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z" in the room "Workshop Room"
    And the organizer tries to assign the talk to the room "Main Hall"
    Then the conference request fails with status 409
    And the talk "Second Talk" is in the schedule from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z" in the room "Workshop Room"

  Scenario: An organizer takes a scheduled talk out of the schedule again
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer schedules the talk from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z" in the room "Main Hall"
    Then the submission eventually shows the time slot and the room "Main Hall"
    When the organizer unschedules the talk
    Then the talk "Introduction to DDD" is eventually taken out of the schedule
    And the submission eventually has no time and room any more
    And the list of the speaker's talks eventually shows the talk "Introduction to DDD" as Accepted at "Test Conference"

  Scenario: The room is free again after a talk was taken out of the schedule
    Given the speaker has a talk titled "First Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer schedules the talk from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z" in the room "Main Hall"
    And the organizer unschedules the talk
    Given the speaker has a talk titled "Second Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer schedules the talk from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z" in the room "Main Hall"
    Then the talk "Second Talk" is in the schedule from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z" in the room "Main Hall"

  Scenario: A talk that was rejected after it was scheduled can be taken out of the schedule
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer schedules the talk from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z" in the room "Main Hall"
    And the organizer rejects the talk
    And the organizer unschedules the talk
    Then the talk "Introduction to DDD" is eventually taken out of the schedule
    And the submission eventually has no time and room any more

  Scenario: A talk that is not scheduled cannot be taken out of the schedule
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer tries to unschedule the talk
    Then the conference request fails with status 409

  Scenario: A talk that is not part of the conference cannot be taken out of the schedule
    When the organizer tries to unschedule a talk that is not part of the conference
    Then the conference request fails with status 404

  Scenario: Another organizer cannot take a talk out of the schedule
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer schedules the talk from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z" in the room "Main Hall"
    Given another organizer is registered
    When the other organizer tries to unschedule the talk
    Then the conference request fails with status 404
    And the talk "Introduction to DDD" is in the schedule from "2027-05-18T09:00:00Z" to "2027-05-18T09:30:00Z" in the room "Main Hall"
