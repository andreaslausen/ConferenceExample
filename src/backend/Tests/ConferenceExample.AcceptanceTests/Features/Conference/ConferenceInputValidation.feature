Feature: Conference input validation

  The API refuses input that makes no sense, whatever the UI lets through: talk types of an
  unrealistic duration (1 to 720 minutes are accepted), conferences that start in the past,
  submission deadlines in the past or after the start of the conference, and a name an organizer
  already uses for another conference.

  Scenario Outline: A talk type needs a realistic duration
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer defines the talk type "Keynote" with a duration of <minutes> minutes for the conference
    Then the conference request fails with status 400

    Examples:
      | minutes |
      | 0       |
      | -5      |
      | 721     |
      | 100000  |

  Scenario Outline: A talk type can last between one minute and twelve hours
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer defines the talk type "Workshop" with a duration of <minutes> minutes for the conference
    Then the conference request succeeds with status 201

    Examples:
      | minutes |
      | 1       |
      | 720     |

  Scenario: A conference cannot start in the past
    Given an organizer is registered
    When the organizer creates a conference named "Yesterday Conference" that started yesterday
    Then the conference request fails with status 400
    And the conference request is refused with the reason "must not start in the past"

  Scenario: A conference can start today
    Given an organizer is registered
    When the organizer creates a conference named "Today Conference" that starts today
    Then the conference request succeeds with status 201

  Scenario: A conference cannot be moved into the past
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer moves the conference to yesterday
    Then the conference request fails with status 400

  Scenario: The other details of a conference whose dates have passed can still be corrected
    Given an organizer is registered
    And a conference exists that started ten days ago
    When the organizer renames the past conference and keeps its dates
    Then the conference request succeeds with status 204

  Scenario: A conference whose dates have passed cannot be moved to other dates in the past
    Given an organizer is registered
    And a conference exists that started ten days ago
    When the organizer moves the past conference by a day
    Then the conference request fails with status 400

  Scenario: A submission deadline cannot lie in the past
    Given an organizer is registered
    When the organizer creates a conference named "Late Deadline Conference" with a submission deadline of 2 hours ago
    Then the conference request fails with status 400
    And the conference request is refused with the reason "deadline must not be in the past"

  Scenario: A submission deadline cannot be moved into the past
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer updates the conference with a submission deadline of 2 hours ago
    Then the conference request fails with status 400

  Scenario: A submission deadline cannot be after the start of the conference
    Given an organizer is registered
    When the organizer creates a conference named "Backwards Deadline Conference" starting on "2099-05-18T00:00:00Z" with a submission deadline of "2099-05-19T10:00:00Z"
    Then the conference request fails with status 400
    And the conference request is refused with the reason "after the start of the conference"

  Scenario: A submission deadline cannot be changed to a moment after the start of the conference
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer updates the conference with the submission deadline "2099-05-19T10:00:00Z" although it starts on "2099-05-18T00:00:00Z"
    Then the conference request fails with status 400

  Scenario: A submission deadline before the start of the conference is accepted
    Given an organizer is registered
    When the organizer creates a conference named "Early Deadline Conference" starting on "2099-05-18T00:00:00Z" with a submission deadline of "2099-05-17T10:00:00Z"
    Then the conference request succeeds with status 201

  Scenario: An organizer cannot create two conferences with the same name
    Given an organizer is registered
    And the organizer has created a conference named "Dev Summit"
    When the organizer creates a conference with the name "Dev Summit"
    Then the conference request fails with status 409
    And the conference request is refused with the reason "already have a conference named"
    And the refusal carries the error code "conference-name-taken"

  Scenario: Upper and lower case and surrounding spaces do not make a name different
    Given an organizer is registered
    And the organizer has created a conference named "Dev Summit"
    When the organizer creates a conference with the name "  dev SUMMIT "
    Then the conference request fails with status 409

  Scenario: Two organizers can use the same name
    Given an organizer is registered
    And another organizer is registered
    And the organizer has created a conference named "Dev Summit"
    When the other organizer creates a conference named "Dev Summit"
    Then the conference request succeeds with status 201

  Scenario: A conference cannot be renamed to the name of another of the organizer's conferences
    Given an organizer is registered
    And the organizer has created a conference named "Dev Summit"
    And the organizer has created a conference named "Dev Days"
    When the organizer renames the conference "Dev Days" to "dev summit"
    Then the conference request fails with status 409

  Scenario: A conference can be renamed to a name that differs from its own only in case
    Given an organizer is registered
    And the organizer has created a conference named "Dev Summit"
    When the organizer renames the conference "Dev Summit" to "DEV SUMMIT"
    Then the conference request succeeds with status 204

  Scenario: The details of a conference cannot take the name of another of the organizer's conferences
    Given an organizer is registered
    And the organizer has created a conference named "Dev Summit"
    And the organizer has created a conference named "Dev Days"
    When the organizer updates the details of the conference "Dev Days" with the name "Dev Summit"
    Then the conference request fails with status 409

  Scenario: The details of a conference can be saved with its own name
    Given an organizer is registered
    And the organizer has created a conference named "Dev Summit"
    When the organizer updates the details of the conference "Dev Summit" with the name "Dev Summit"
    Then the conference request succeeds with status 204
