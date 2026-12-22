Feature: Registration

  An account needs a plausible email address and a password of at least 8 characters that
  contains a letter and a digit.

  Scenario: Someone registers with a valid email address and password
    When someone registers with the email "jane.doe@example.com" and the password "Sup3rSecret"
    Then the registration succeeds

  Scenario Outline: A password that is too weak is refused
    When someone registers with the email "weak.password@example.com" and the password "<password>"
    Then the registration is refused with status 400
    And the registration error mentions "password"
    And the refusal carries the error code "password-too-weak"

    Examples:
      | password       |
      | 1              |
      | abc1234        |
      | onlyletters    |
      | 123456789      |

  Scenario Outline: An email address that is not valid is refused
    When someone registers with the email "<email>" and the password "Sup3rSecret"
    Then the registration is refused with status 400
    And the registration error mentions "email"
    And the refusal carries the error code "email-invalid"

    Examples:
      | email               |
      | keine-mail          |
      | jane@localhost      |
      | @example.com        |
      | jane@               |
      | jane doe@example.com |
      | Jane <jane@example.com> |

  Scenario: An empty email address is refused
    When someone registers with the email "" and the password "Sup3rSecret"
    Then the registration is refused with status 400
    And the registration error mentions "email"
    And the refusal carries the error code "email-required"

  Scenario: An email address cannot be registered twice
    When someone registers with the email "jane.doe@example.com" and the password "Sup3rSecret"
    And someone registers with the email "jane.doe@example.com" and the password "Sup3rSecret"
    Then the registration is refused with status 400
    And the refusal carries the error code "email-already-registered"

  Scenario: A refused registration does not create an account
    When someone registers with the email "no.account@example.com" and the password "1"
    And someone registers with the email "no.account@example.com" and the password "Sup3rSecret"
    Then the registration succeeds
