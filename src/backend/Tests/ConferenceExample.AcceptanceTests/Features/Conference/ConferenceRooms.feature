Feature: Conference Rooms

  An organizer adds rooms to a conference and removes them again. The conference is rebuilt
  from its stored events every time it is used, so it must stay loadable afterwards.

  Scenario: A conference can be loaded after a room was added
    Given an organizer is registered
    And a conference exists
    When the organizer adds the room "Main Hall" to the conference
    Then the room is added with status 201
    And the conference has the rooms "Main Hall"

  Scenario: A conference can be loaded after a room was removed
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    When the organizer removes the room "Main Hall" from the conference
    Then the room is removed with status 204
    And the conference has no rooms
