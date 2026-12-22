Feature: Conference Program Calendar

  Visitors can download the published program as an iCalendar file (.ics) to import it into
  their calendar. It lists the same talks as the program: accepted and scheduled ones, and only
  once the organizer has published the program.

  Scenario: The published program can be downloaded as a calendar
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
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    Then the public program calendar eventually has the event "Introduction to DDD" in the room "Main Hall" from "20990518T090000Z" to "20990518T093000Z"
    And the calendar event "Introduction to DDD" is described by "Session\nJane Doe, John Smith\n\nAn overview of Domain-Driven Design"

  Scenario: The calendar is not available before the program is published
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    Then the public program calendar is not available

  Scenario: The calendar does not list a talk that was rejected
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Rejected Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer rejects the talk
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    Then the public program calendar eventually has the event "Introduction to DDD" in the room "Main Hall" from "20990518T090000Z" to "20990518T093000Z"
    And the public program calendar does not list the talk "Rejected Talk"

  Scenario: Special characters and long texts are written as the format requires
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    When the speaker creates a talk titled "Fast, Faster; Fastest" with abstract "Über Größen, Maß, und eine sehr lange Beschreibung, die über mehrere Zeilen laufen muss, weil sie weit mehr als fünfundsiebzig Byte lang ist."
    And the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    Then the public program calendar eventually has the event "Fast, Faster; Fastest" in the room "Main Hall" from "20990518T090000Z" to "20990518T093000Z"
    And the public program calendar has no line longer than 75 bytes
    And the calendar event "Fast, Faster; Fastest" is described by "Session\nJane Doe\n\nÜber Größen, Maß, und eine sehr lange Beschreibung, die über mehrere Zeilen laufen muss, weil sie weit mehr als fünfundsiebzig Byte lang ist."
