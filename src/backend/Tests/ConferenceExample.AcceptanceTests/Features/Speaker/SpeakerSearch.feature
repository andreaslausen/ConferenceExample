Feature: Speaker Search

  A speaker finds other speakers by name, for example to add them as co-speaker without having
  to know their speaker id. The search needs at least three characters, matches parts of the
  first or last name regardless of case, is paginated, and only reveals the speaker's id and
  name. Searching speakers themselves are not listed.

  Scenario: A speaker finds another speaker by a part of the last name
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    When the speaker searches for speakers matching "smi" once "John Smith" is found
    Then the search finds exactly "John Smith"
    And the search finds the other speaker's id
    And the search reveals nothing but id and name

  Scenario: The search ignores case and matches the first name
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    When the speaker searches for speakers matching "JOHN" once "John Smith" is found
    Then the search finds exactly "John Smith"

  Scenario: The search matches a full name
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    When the speaker searches for speakers matching "john smith" once "John Smith" is found
    Then the search finds exactly "John Smith"

  Scenario: The search does not list the searching speaker
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    When the other speaker searches for speakers matching "Jan" once "Jane Doe" is found
    Then the search finds exactly "Jane Doe"
    When the speaker searches for speakers matching "Jan"
    Then the search finds no speakers

  Scenario: The search term is taken literally
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    When the speaker searches for speakers matching "Joh" once "John Smith" is found
    And the speaker searches for speakers matching "J.hn"
    Then the search finds no speakers

  Scenario: The search results are paginated
    Given a speaker is registered
    And the speaker has a profile
    And 3 further speakers with profiles are registered
    When the speaker searches for speakers matching "Further" with page 1 and page size 2 once 3 speakers are found
    Then the search returns 2 speakers out of 3
    When the speaker searches for speakers matching "Further" with page 2 and page size 2
    Then the search returns 1 speaker out of 3

  Scenario: A search term that is too short is rejected
    Given a speaker is registered
    And the speaker has a profile
    When the speaker searches for speakers matching "Jo"
    Then the speaker search is rejected with status 400

  Scenario: A page size above the maximum is rejected
    Given a speaker is registered
    And the speaker has a profile
    When the speaker searches for speakers matching "Smith" with page 1 and page size 21
    Then the speaker search is rejected with status 400

  Scenario: An organizer cannot search for speakers
    Given an organizer is registered
    When the organizer searches for speakers matching "Smith"
    Then the speaker search is rejected with status 403

  Scenario: An anonymous user cannot search for speakers
    When an anonymous user searches for speakers matching "Smith"
    Then the speaker search is rejected with status 401
