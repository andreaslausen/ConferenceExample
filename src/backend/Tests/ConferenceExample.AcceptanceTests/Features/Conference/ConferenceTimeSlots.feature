Feature: Conference Time Slots

  An organizer defines the time slots of a conference's schedule grid and removes them again. The
  time slot list is a read model projected from the conference's time slot events.

  Scenario: The conference lists a time slot after it was added
    Given an organizer is registered
    And a conference exists
    When the organizer adds the time slot from "2099-05-18T09:00:00Z" to "2099-05-18T10:00:00Z" to the conference
    Then the time slot is added with status 201
    And the conference has the time slots "2099-05-18T09:00:00Z - 2099-05-18T10:00:00Z"

  Scenario: The conference lists its time slots in chronological order
    Given an organizer is registered
    And a conference exists
    And the organizer has added the time slot from "2099-05-18T11:00:00Z" to "2099-05-18T12:00:00Z" to the conference
    And the organizer has added the time slot from "2099-05-18T09:00:00Z" to "2099-05-18T10:00:00Z" to the conference
    Then the conference has the time slots "2099-05-18T09:00:00Z - 2099-05-18T10:00:00Z, 2099-05-18T11:00:00Z - 2099-05-18T12:00:00Z"

  Scenario: The conference no longer lists a time slot after it was removed
    Given an organizer is registered
    And a conference exists
    And the organizer has added the time slot from "2099-05-18T09:00:00Z" to "2099-05-18T10:00:00Z" to the conference
    When the organizer removes the time slot starting at "2099-05-18T09:00:00Z" from the conference
    Then the time slot is removed with status 204
    And the conference has no time slots

  Scenario: A time slot must end after it starts
    Given an organizer is registered
    And a conference exists
    When the organizer adds the time slot from "2099-05-18T10:00:00Z" to "2099-05-18T10:00:00Z" to the conference
    Then the conference request fails with status 409
    And the conference has no time slots

  Scenario: The same time slot cannot be added twice
    Given an organizer is registered
    And a conference exists
    And the organizer has added the time slot from "2099-05-18T09:00:00Z" to "2099-05-18T10:00:00Z" to the conference
    When the organizer adds the time slot from "2099-05-18T09:00:00Z" to "2099-05-18T10:00:00Z" to the conference
    Then the conference request fails with status 409
    And the conference has the time slots "2099-05-18T09:00:00Z - 2099-05-18T10:00:00Z"

  Scenario: Another organizer cannot tell that a conference's time slots exist
    Given an organizer is registered
    And a conference exists
    And the organizer has added the time slot from "2099-05-18T09:00:00Z" to "2099-05-18T10:00:00Z" to the conference
    And another organizer is registered
    When the other organizer requests "/time-slots" of the conference
    Then the conference request fails with status 404

  Scenario: Another organizer cannot change a conference's time slots
    Given an organizer is registered
    And a conference exists
    And another organizer is registered
    When the other organizer tries to add the time slot from "2099-05-18T09:00:00Z" to "2099-05-18T10:00:00Z" to the conference
    Then the conference request fails with status 404
    And the conference has no time slots

  Scenario: A time slot must lie on the days of the conference
    Given an organizer is registered
    And a conference exists
    When the organizer adds the time slot from "2099-06-01T09:00:00Z" to "2099-06-01T10:00:00Z" to the conference
    Then the conference request fails with status 409
    And the conference has no time slots
