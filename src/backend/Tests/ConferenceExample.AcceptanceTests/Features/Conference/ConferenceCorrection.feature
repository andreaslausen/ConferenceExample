Feature: Correcting a conference

  An organizer can correct a conference after its call for speakers was opened or closed: name,
  dates, venue, address, description, website, speaker notes and submission deadline stay open
  until the program is published. The other contexts follow: the speakers' submission lists show
  the new name, and a postponed deadline lets speakers submit again. The dates may only move as
  long as every time slot and scheduled talk still lies on the conference's days, and once the
  call is open the dates and the address cannot be taken away.

  Scenario: The name, dates and venue are corrected after the call for speakers was opened
    Given an organizer is registered
    And a conference exists
    When the organizer corrects the conference to the name "Corrected Conference", the venue "Congress Center" in "Hamburg" and the dates "2099-06-01T00:00:00Z" - "2099-06-02T00:00:00Z"
    Then the conference request succeeds with status 204
    And the conference details eventually show "Corrected Conference" at the venue "Congress Center" in "Hamburg" from "2099-06-01T00:00:00Z" to "2099-06-02T00:00:00Z"

  Scenario: The name is corrected after the call for speakers was closed
    Given an organizer is registered
    And a conference exists
    And the organizer closes the call for speakers
    When the organizer renames the conference to "Corrected Conference"
    Then the conference request succeeds with status 204
    And the conference details eventually show the conference "Corrected Conference" at "Test Location" with status CallForSpeakersClosed and 1 talk type

  Scenario: The description, website, notes and deadline are corrected after the call for speakers was opened
    Given an organizer is registered
    And a conference exists
    When the organizer corrects the conference to the description "Corrected", the website "https://example.com/new", the speaker notes "Corrected notes" and the submission deadline "2099-03-01T12:00:00Z"
    Then the conference request succeeds with status 204
    And the conference details eventually show the description "Corrected", the website "https://example.com/new", the speaker notes "Corrected notes" and the submission deadline "2099-03-01T12:00:00Z"

  Scenario: A rename reaches the submissions of the speakers
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer renames the conference to "Corrected Conference"
    Then the conference request succeeds with status 204
    And the submission shows the conference name "Corrected Conference"

  Scenario: Corrected details reach the submissions of the speakers
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer corrects the conference to the name "Corrected Conference"
    Then the conference request succeeds with status 204
    And the submission shows the conference name "Corrected Conference"

  Scenario: A postponed deadline lets speakers submit again
    Given an organizer is registered
    And a conference exists whose submission deadline ended an hour ago
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the Talk context knows that the conference is closed for submissions
    When the organizer moves the submission deadline to "2099-05-17T10:00:00Z"
    Then the conference request succeeds with status 204
    Given the Talk context knows that the conference accepts submissions again
    When the speaker submits the talk to the conference
    Then the submission is accepted with status 202
    And the submission eventually has status Submitted

  Scenario: The dates can move while every time slot stays on a conference day
    Given an organizer is registered
    And a conference exists
    And the organizer has added the time slot from "2099-05-18T09:00:00Z" to "2099-05-18T10:00:00Z" to the conference
    When the organizer moves the conference to "2099-05-17T00:00:00Z" - "2099-05-18T00:00:00Z"
    Then the conference request succeeds with status 204
    And the conference details eventually show "Test Conference" at the venue "Test Location" in "Test City" from "2099-05-17T00:00:00Z" to "2099-05-18T00:00:00Z"

  Scenario: The dates cannot move away from a time slot
    Given an organizer is registered
    And a conference exists
    And the organizer has added the time slot from "2099-05-18T09:00:00Z" to "2099-05-18T10:00:00Z" to the conference
    When the organizer moves the conference to "2099-06-01T00:00:00Z" - "2099-06-02T00:00:00Z"
    Then the conference request fails with status 409
    And the conference request is refused with the reason "time slots or scheduled talks lie outside"
    And the conference details eventually show "Test Conference" at the venue "Test Location" in "Test City" from "2099-05-18T00:00:00Z" to "2099-05-19T00:00:00Z"

  Scenario: The dates cannot move away from a scheduled talk
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer moves the conference to "2099-06-01T00:00:00Z" - "2099-06-02T00:00:00Z"
    Then the conference request fails with status 409
    And the conference request is refused with the reason "time slots or scheduled talks lie outside"
    And the talk "Introduction to DDD" is in the schedule from "2099-05-18T09:00:00Z" to "2099-05-18T09:30:00Z" in the room "Main Hall"

  Scenario: The dates and the address cannot be taken away once the call for speakers is open
    Given an organizer is registered
    And a conference exists
    When the organizer updates the conference with only its name
    Then the conference request fails with status 409
    And the conference request is refused with the reason "cannot be removed"
    And the conference details eventually show "Test Conference" at the venue "Test Location" in "Test City" from "2099-05-18T00:00:00Z" to "2099-05-19T00:00:00Z"

  Scenario: A conference cannot be moved into the past after the call for speakers was opened
    Given an organizer is registered
    And a conference exists
    When the organizer corrects the conference to start yesterday
    Then the conference request fails with status 400
    And the conference request is refused with the reason "must not start in the past"

  Scenario: A deadline in the past is refused after the call for speakers was opened
    Given an organizer is registered
    And a conference exists
    When the organizer corrects the conference to a submission deadline of 2 hours ago
    Then the conference request fails with status 400
    And the conference request is refused with the reason "deadline must not be in the past"

  Scenario: A conference cannot take the name of another of the organizer's conferences after the call for speakers was opened
    Given an organizer is registered
    And the organizer has created a conference named "Dev Summit"
    And a conference exists
    When the organizer renames the conference to "dev summit"
    Then the conference request fails with status 409
    And the conference request is refused with the reason "already have a conference named"
    And the refusal carries the error code "conference-name-taken"
    When the organizer corrects the conference to the name "DEV SUMMIT"
    Then the conference request fails with status 409
