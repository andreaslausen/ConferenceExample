Feature: Registration

  An account needs a plausible email address and a password of at least 8 characters that
  contains a letter and a digit. Registering as an organizer additionally needs the invitation
  code the operator configured; speakers register freely.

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

  Scenario: Someone registers as an organizer with the invitation code
    When someone registers as an organizer with the email "olivia.organizer@example.com" and the correct invitation code
    Then the registration succeeds

  Scenario Outline: Registering as an organizer with a wrong or missing invitation code is refused
    When someone registers as an organizer with the email "olivia.organizer@example.com" and the invitation code "<code>"
    Then the registration is refused with status 403
    And the registration error mentions "invitation code"
    And the refusal carries the error code "<errorCode>"

    Examples:
      | code                 | errorCode                |
      |                      | invitation-code-required |
      | wrong-code           | invitation-code-invalid  |
      | TEST-ORGANIZER-CODE  | invitation-code-invalid  |
      | test-organizer-code2 | invitation-code-invalid  |

  Scenario: Registering as an organizer without an invitation code is refused
    When someone registers as an organizer with the email "olivia.organizer@example.com" and no invitation code
    Then the registration is refused with status 403
    And the registration error mentions "invitation code is required"
    And the refusal carries the error code "invitation-code-required"

  Scenario: A refused organizer registration does not create an account
    When someone registers as an organizer with the email "olivia.organizer@example.com" and the invitation code "wrong-code"
    And someone registers as an organizer with the email "olivia.organizer@example.com" and the correct invitation code
    Then the registration succeeds

  Scenario: A speaker registers without an invitation code
    When someone registers with the email "sam.speaker@example.com" and the password "Sup3rSecret"
    Then the registration succeeds

  Scenario: A speaker is not asked for the invitation code, whatever is sent along
    When someone registers as a speaker with the email "sam.speaker@example.com" and the invitation code "wrong-code"
    Then the registration succeeds

  Scenario: Organizer registration is disabled when no invitation code is configured
    Given no invitation code is configured for organizers
    When someone registers as an organizer with the email "olivia.organizer@example.com" and the invitation code "test-organizer-code"
    Then the registration is refused with status 403
    And the registration error mentions "no invitation code is configured"
    And the refusal carries the error code "organizer-registration-disabled"

  Scenario: An empty invitation code does not match a missing configuration
    Given no invitation code is configured for organizers
    When someone registers as an organizer with the email "olivia.organizer@example.com" and the invitation code ""
    Then the registration is refused with status 403

  Scenario: Speakers can still register when organizer registration is disabled
    Given no invitation code is configured for organizers
    When someone registers with the email "sam.speaker@example.com" and the password "Sup3rSecret"
    Then the registration succeeds
