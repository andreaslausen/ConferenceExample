Feature: Logging

  The API writes what happens to its log: one line per HTTP request, one line per handled command,
  and a warning for a refused login. The log never contains an e-mail address or a password.

  Scenario: Every request is logged once, with its status
    When someone registers with the email "log.request@example.com" and the password "Sup3rSecret"
    Then the API logged exactly one request line for "POST /api/auth/register" with status 200

  Scenario: A command is logged when it has been handled
    Given an organizer is registered
    When the organizer creates a conference named "Logged Conf" without any other details
    Then the API logged the command "CreateConferenceCommand"

  Scenario: A failed login is logged as a warning without the credentials
    Given someone registered with the email "log.login@example.com" and the password "Sup3rSecret"
    When someone logs in with the email "log.login@example.com" and the password "wrong-Passw0rd"
    Then the API logged a warning about the failed login
    And no log line contains "log.login@example.com"
    And no log line contains "wrong-Passw0rd"
    And no log line contains "Sup3rSecret"

  Scenario: A delivery that is merely too early is logged as a warning
    Given an organizer is registered
    And a conference exists
    And the Conference context cannot store speaker profiles
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk before the Conference context knows every speaker
    Then the API logged the failed delivery of "talk.talk-submitted.v1" on attempt 1 as Warning

  Scenario: A delivery that stays too early is logged as an error
    Given an organizer is registered
    And a conference exists
    And the Conference context cannot store speaker profiles
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And event delivery is down
    When the speaker submits the talk before the Conference context knows every speaker
    And the delivery of every waiting integration event has already failed 5 times
    And event delivery is restarted
    Then the API logged the failed delivery of "talk.talk-submitted.v1" on attempt 6 as Error

  Scenario: An unexpected failure of a delivery is logged as an error right away
    Given a speaker is registered
    And the next delivery of a speaker profile event fails
    When the speaker creates a profile named "Jane" "Doe"
    Then the API logged the failed delivery of "SpeakerProfileCreatedEvent" on attempt 1 as Error
