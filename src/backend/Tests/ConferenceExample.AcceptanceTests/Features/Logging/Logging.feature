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
