Feature: Speaker Profile Details

  Besides name and biography a speaker's profile can state the company or organization they speak
  for, a web site and up to three further links. All of it is optional. The organizer sees
  company and links with a submission, as they were when the talk was submitted; a speaker who
  changes their profile later does not change what a conference has received.

  Scenario: A speaker creates a profile with company and links
    Given a speaker is registered
    When the speaker creates a profile with the company "Example GmbH", the website "https://example.com" and the links "https://blog.example.com, https://social.example.com/jane"
    Then the profile has the company "Example GmbH", the website "https://example.com" and the links "https://blog.example.com, https://social.example.com/jane"

  Scenario: Company and links are optional
    Given a speaker is registered
    When the speaker creates a profile with the company "", the website "" and the links ""
    Then the profile has the company "", the website "" and the links ""

  Scenario: A speaker who has a profile without company and links can add them
    Given a speaker is registered
    And the speaker has a profile
    When the speaker updates their profile with the company "Example GmbH", the website "https://example.com" and the links ""
    Then the profile has the company "Example GmbH", the website "https://example.com" and the links ""

  Scenario: Updating the profile replaces company and links as a whole
    Given a speaker is registered
    When the speaker creates a profile with the company "Example GmbH", the website "https://example.com" and the links "https://blog.example.com"
    Then the profile has the company "Example GmbH", the website "https://example.com" and the links "https://blog.example.com"
    When the speaker updates their profile with the company "Other AG", the website "" and the links "https://social.example.com/jane"
    Then the profile has the company "Other AG", the website "" and the links "https://social.example.com/jane"
    When the speaker updates their profile with the company "", the website "" and the links ""
    Then the profile has the company "", the website "" and the links ""

  Scenario: Surrounding white space is dropped
    Given a speaker is registered
    When the speaker creates a profile with the company "  Example GmbH ", the website " https://example.com " and the links ""
    Then the profile has the company "Example GmbH", the website "https://example.com" and the links ""

  Scenario Outline: A link must be an absolute http or https URL
    Given a speaker is registered
    When the speaker creates a profile with the company "", the website "<website>" and the links ""
    Then the profile request is rejected with status 400

    Examples:
      | website              |
      | example.com          |
      | ftp://example.com    |
      | javascript:alert(1)  |
      | /relative/path       |

  Scenario: The further links are checked as well
    Given a speaker is registered
    When the speaker creates a profile with the company "", the website "https://example.com" and the links "https://blog.example.com, not a link"
    Then the profile request is rejected with status 400

  Scenario: A profile has at most three further links
    Given a speaker is registered
    When the speaker creates a profile with the company "", the website "" and the links "https://a.example.com, https://b.example.com, https://c.example.com, https://d.example.com"
    Then the profile request is rejected with status 400
    When the speaker creates a profile with the company "", the website "" and the links "https://a.example.com, https://b.example.com, https://c.example.com"
    Then the profile has the company "", the website "" and the links "https://a.example.com, https://b.example.com, https://c.example.com"

  Scenario: A link has at most 200 characters
    Given a speaker is registered
    When the speaker creates a profile with a website of 201 characters
    Then the profile request is rejected with status 400
    When the speaker creates a profile with a website of 200 characters
    Then the profile has a website of 200 characters

  Scenario: The company has at most 100 characters
    Given a speaker is registered
    When the speaker creates a profile with a company of 101 characters
    Then the profile request is rejected with status 400
    When the speaker creates a profile with a company of 100 characters
    Then the profile has a company of 100 characters

  Scenario: An invalid update leaves the profile as it was
    Given a speaker is registered
    When the speaker creates a profile with the company "Example GmbH", the website "https://example.com" and the links ""
    Then the profile has the company "Example GmbH", the website "https://example.com" and the links ""
    When the speaker updates their profile with the company "Other AG", the website "nonsense" and the links ""
    Then the profile request is rejected with status 400
    And the profile has the company "Example GmbH", the website "https://example.com" and the links ""

  Scenario: Another speaker can read company and links of a profile
    Given a speaker is registered
    And another speaker is registered
    When the speaker creates a profile with the company "Example GmbH", the website "https://example.com" and the links "https://blog.example.com"
    Then the other speaker eventually sees the profile of the speaker with the company "Example GmbH", the website "https://example.com" and the links "https://blog.example.com"

  Scenario: The organizer sees company and links of the speaker with the submission
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile with the company "Example GmbH", the website "https://example.com" and the links "https://blog.example.com"
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the organizer sees the speaker of the talk from "Example GmbH" with the links "https://example.com, https://blog.example.com"

  Scenario: A speaker without company and links shows none to the organizer
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the organizer sees the speaker of the talk from "" with the links ""

  Scenario: A later profile change does not reach an existing submission
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile with the company "Example GmbH", the website "https://example.com" and the links ""
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the speaker updates their profile with the company "Other AG", the website "https://other.example.com" and the links ""
    Then the profile has the company "Other AG", the website "https://other.example.com" and the links ""
    And the organizer sees the speaker of the talk from "Example GmbH" with the links "https://example.com"

  Scenario: The organizer sees company and links of the co-speakers who accepted
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile with the company "Co AG" and the website "https://co.example.com"
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    And the other speaker has accepted the invitation
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the organizer sees the co-speaker of the talk from "Co AG" with the links "https://co.example.com"
