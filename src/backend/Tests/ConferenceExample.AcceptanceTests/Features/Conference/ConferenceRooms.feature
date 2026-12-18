Feature: Conference Rooms

  An organizer adds rooms to a conference, gives them a capacity, renames them and removes them
  again. The room list is a read model projected from the conference's room events. A room that
  scheduled talks sit in keeps its name (their schedule carries it), but its capacity can still be
  changed; once the program is published the rooms are locked.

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

  Scenario: A room is added with a capacity
    Given an organizer is registered
    And a conference exists
    When the organizer adds the room "Main Hall" with a capacity of 250 to the conference
    Then the room is added with status 201
    And the conference has the room "Main Hall" with a capacity of 250

  Scenario: A room without a capacity has none
    Given an organizer is registered
    And a conference exists
    When the organizer adds the room "Main Hall" to the conference
    Then the conference has the room "Main Hall" without a capacity

  Scenario Outline: A room needs a capacity that makes sense
    Given an organizer is registered
    And a conference exists
    When the organizer adds the room "Main Hall" with a capacity of <capacity> to the conference
    Then the conference request fails with status 400
    And the conference has no rooms

    Examples:
      | capacity |
      | 0        |
      | -5       |
      | 10001    |
      | 1000000  |

  Scenario Outline: A room holds between one and ten thousand people
    Given an organizer is registered
    And a conference exists
    When the organizer adds the room "Main Hall" with a capacity of <capacity> to the conference
    Then the room is added with status 201
    And the conference has the room "Main Hall" with a capacity of <capacity>

    Examples:
      | capacity |
      | 1        |
      | 10000    |

  Scenario: A room is renamed and given a capacity
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    When the organizer changes the room "Main Hall" to the name "Elbe Hall" and a capacity of 120
    Then the conference request succeeds with status 204
    And the conference has the rooms "Elbe Hall"
    And the conference has the room "Elbe Hall" with a capacity of 120

  Scenario: A capacity is changed and removed again
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" with a capacity of 250 to the conference
    When the organizer changes the room "Main Hall" to the name "Main Hall" and a capacity of 300
    Then the conference request succeeds with status 204
    And the conference has the room "Main Hall" with a capacity of 300
    When the organizer changes the room "Main Hall" to the name "Main Hall" without a capacity
    Then the conference request succeeds with status 204
    And the conference has the room "Main Hall" without a capacity

  Scenario: Only the room that was changed changes
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" with a capacity of 250 to the conference
    And the organizer has added the room "Workshop Room" with a capacity of 30 to the conference
    When the organizer changes the room "Workshop Room" to the name "Lab" and a capacity of 40
    Then the conference request succeeds with status 204
    And the conference has the rooms "Lab, Main Hall"
    And the conference has the room "Main Hall" with a capacity of 250
    And the conference has the room "Lab" with a capacity of 40

  Scenario Outline: A changed room needs a capacity that makes sense
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" with a capacity of 250 to the conference
    When the organizer changes the room "Main Hall" to the name "Main Hall" and a capacity of <capacity>
    Then the conference request fails with status 400
    And the conference has the room "Main Hall" with a capacity of 250

    Examples:
      | capacity |
      | 0        |
      | -1       |
      | 10001    |

  Scenario: A room cannot take the name of another room
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And the organizer has added the room "Workshop Room" to the conference
    When the organizer changes the room "Workshop Room" to the name "MAIN HALL" and a capacity of 20
    Then the conference request fails with status 409
    And the conference request is refused with the reason "already exists"
    And the conference has the rooms "Main Hall, Workshop Room"

  Scenario: A room that is not part of the conference cannot be changed
    Given an organizer is registered
    And a conference exists
    When the organizer changes an unknown room to the name "Elbe Hall"
    Then the conference request fails with status 404

  Scenario: Another organizer cannot rename a conference's rooms
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And another organizer is registered
    When the other organizer tries to change the room "Main Hall" to the name "Elbe Hall"
    Then the conference request fails with status 404
    And the conference has the rooms "Main Hall"

  Scenario: A room a talk is scheduled in keeps its name but can change its capacity
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer changes the room "Main Hall" to the name "Elbe Hall" and a capacity of 120
    Then the conference request fails with status 409
    And the conference request is refused with the reason "cannot be renamed"
    And the conference has the rooms "Main Hall"
    When the organizer changes the room "Main Hall" to the name "Main Hall" and a capacity of 120
    Then the conference request succeeds with status 204
    And the conference has the room "Main Hall" with a capacity of 120
    And the talk "Introduction to DDD" is in the schedule from "2099-05-18T09:00:00Z" to "2099-05-18T09:30:00Z" in the room "Main Hall"

  Scenario: A room can be renamed once its talk was taken out of the schedule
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
    And the organizer changes the room "Main Hall" to the name "Elbe Hall" and a capacity of 120
    Then the conference request succeeds with status 204
    And the conference has the room "Elbe Hall" with a capacity of 120
