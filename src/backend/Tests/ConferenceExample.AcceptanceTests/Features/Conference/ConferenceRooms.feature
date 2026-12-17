Feature: Conference Rooms

  An organizer adds rooms to a conference and removes them again. The room list is a read model
  projected from the conference's room events.

  Scenario: The conference lists a room after it was added
    Given an organizer is registered
    And a conference exists
    When the organizer adds the room "Main Hall" to the conference
    Then the room is added with status 201
    And the conference has the rooms "Main Hall"

  Scenario: The conference no longer lists a room after it was removed
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    When the organizer removes the room "Main Hall" from the conference
    Then the room is removed with status 204
    And the conference has no rooms

  Scenario: Another organizer cannot tell that a conference's rooms exist
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And another organizer is registered
    When the other organizer requests "/rooms" of the conference
    Then the conference request fails with status 404

  Scenario: Another organizer cannot change a conference's rooms
    Given an organizer is registered
    And a conference exists
    And another organizer is registered
    When the other organizer tries to add the room "Main Hall" to the conference
    Then the conference request fails with status 404
    And the conference has no rooms

  Scenario: A room a talk is scheduled in cannot be removed
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer removes the room "Main Hall" from the conference
    Then the conference request fails with status 409
    And the conference request is refused because the room is used by scheduled talks
    And the conference has the rooms "Main Hall"

  Scenario: A room can be removed once its talk was taken out of the schedule
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer unschedules the talk
    And the organizer removes the room "Main Hall" from the conference
    Then the room is removed with status 204
    And the conference has no rooms
