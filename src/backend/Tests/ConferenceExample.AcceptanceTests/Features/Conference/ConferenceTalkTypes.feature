Feature: Conference Talk Types

  An organizer renames the talk types of a conference and gives them another duration, as long as
  the conference is a draft (like defining and removing them). The talk types are a read model
  projected from the conference's talk type events.

  Scenario: A talk type is renamed and given another duration
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer changes the talk type "Session" to the name "Lecture" and 50 minutes
    Then the conference request succeeds with status 204
    And the conference offers the talk type "Lecture" of 50 minutes
    And the conference no longer offers the talk type "Session"

  Scenario: Only the talk type that was changed changes
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    And the organizer has defined the talk type "Workshop" of 90 minutes for the conference
    When the organizer changes the talk type "Workshop" to the name "Hands-on" and 120 minutes
    Then the conference request succeeds with status 204
    And the conference offers the talk type "Hands-on" of 120 minutes
    And the conference offers the talk type "Session" of 30 minutes
    And the conference no longer offers the talk type "Workshop"

  Scenario Outline: A changed talk type lasts between one minute and twelve hours
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer changes the talk type "Session" to the name "Session" and <minutes> minutes
    Then the conference request <outcome>

    Examples:
      | minutes | outcome                |
      | 0       | fails with status 400  |
      | -5      | fails with status 400  |
      | 721     | fails with status 400  |
      | 100000  | fails with status 400  |
      | 1       | succeeds with status 204 |
      | 720     | succeeds with status 204 |

  Scenario: A talk type cannot take the name of another talk type
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    And the organizer has defined the talk type "Workshop" of 90 minutes for the conference
    When the organizer changes the talk type "Workshop" to the name "SESSION" and 90 minutes
    Then the conference request fails with status 409
    And the conference request is refused with the reason "already exists"
    And the conference offers the talk type "Workshop" of 90 minutes

  Scenario: A talk type keeps its name when only the duration changes
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer changes the talk type "Session" to the name "Session" and 45 minutes
    Then the conference request succeeds with status 204
    And the conference offers the talk type "Session" of 45 minutes

  Scenario: A talk type cannot be changed once the call for speakers is open
    Given an organizer is registered
    And a conference exists
    When the organizer changes the talk type "Session" to the name "Lecture" and 50 minutes
    Then the conference request fails with status 409
    And the conference request is refused with the reason "cannot be edited"
    And the conference offers the talk type "Session" of 30 minutes

  Scenario: A talk type that is not part of the conference cannot be changed
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer changes an unknown talk type to the name "Lecture" and 50 minutes
    Then the conference request fails with status 404

  Scenario: Another organizer cannot change a conference's talk types
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    And another organizer is registered
    When the other organizer tries to change the talk type "Session" to the name "Lecture" and 50 minutes
    Then the conference request fails with status 404
    And the conference offers the talk type "Session" of 30 minutes
