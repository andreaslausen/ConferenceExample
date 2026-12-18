Feature: Conference master data and the submission deadline

  A conference can carry a description, a web site and notes for speakers, and its call for
  speakers can have a submission deadline. All of them are optional and follow the rules of the
  other conference details: they are replaced as a whole and can only be changed while the
  conference is a draft. After the deadline no talk can be submitted any more, although the call
  stays open until the organizer closes it.

  Scenario: An organizer creates a conference with description, website, notes and deadline
    Given an organizer is registered
    When the organizer creates a conference named "Described Conference" with the description "All about software", the website "https://example.com/conf", the speaker notes "Keep it practical" and the submission deadline "2099-03-01T12:00:00Z"
    Then the conference is created
    And the conference details eventually show the description "All about software", the website "https://example.com/conf", the speaker notes "Keep it practical" and the submission deadline "2099-03-01T12:00:00Z"

  Scenario: An organizer replaces and removes the description, website, notes and deadline
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer updates the conference with the description "Old", the website "https://old.example.com", the speaker notes "Old notes" and the submission deadline "2099-02-01T10:00:00Z"
    Then the conference details eventually show the description "Old", the website "https://old.example.com", the speaker notes "Old notes" and the submission deadline "2099-02-01T10:00:00Z"
    When the organizer updates the conference with the description "New", the website "https://new.example.com", the speaker notes "New notes" and the submission deadline "2099-03-01T12:00:00Z"
    Then the conference details eventually show the description "New", the website "https://new.example.com", the speaker notes "New notes" and the submission deadline "2099-03-01T12:00:00Z"
    When the organizer updates the conference with only its name
    Then the conference details eventually show no description, website, speaker notes or submission deadline

  Scenario: Blank description and notes count as not provided
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer updates the conference with the description "Old", the website "https://old.example.com", the speaker notes "Old notes" and the submission deadline "2099-02-01T10:00:00Z"
    And the organizer updates the conference with a blank description, website and speaker notes
    Then the conference details eventually show no description, website, speaker notes or submission deadline

  Scenario Outline: A website that is not an http or https address is refused
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer updates the conference with the website "<website>"
    Then the conference request fails with status 400

    Examples:
      | website             |
      | example.com         |
      | ftp://example.com   |
      | javascript:alert(1) |

  Scenario: A website that is not an address cannot be given when creating a conference either
    Given an organizer is registered
    When the organizer creates a conference named "Bad Website Conference" with the website "not a url"
    Then the conference request fails with status 400

  Scenario: A description that is too long is refused
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer updates the conference with a description that is too long
    Then the conference request fails with status 400

  Scenario: The description, website and notes cannot be changed once the call for speakers is open
    Given an organizer is registered
    And a conference exists
    When the organizer updates the conference with the description "Too late", the website "https://example.com", the speaker notes "Too late" and the submission deadline "2099-03-01T12:00:00Z"
    Then the conference request fails with status 409

  Scenario: Everybody sees the description, website and notes of a conference that is accepting submissions
    Given an organizer is registered
    And a conference exists with the description "All about software", the website "https://example.com/conf" and the speaker notes "Keep it practical"
    Then an anonymous visitor eventually sees the conference with the description "All about software", the website "https://example.com/conf" and the speaker notes "Keep it practical"

  Scenario: A submission before the deadline is taken into review
    Given an organizer is registered
    And a conference exists whose submission deadline ends in an hour
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission is accepted with status 202
    And the submission eventually has status Submitted

  Scenario: A submission after the deadline is refused right away although the call is still open
    Given an organizer is registered
    And a conference exists whose submission deadline ended an hour ago
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the Talk context knows that the conference is closed for submissions
    When the speaker submits the talk to the conference
    Then the submission is rejected with status 409
    And the talk has 0 submissions

  Scenario: The conference turns a late submission away even when the speaker's side did not notice the deadline
    Given an organizer is registered
    And a conference exists whose submission deadline ended an hour ago
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the API's clock is set back by 2 hours
    When the speaker submits the talk to the conference
    Then the submission is accepted with status 202
    And the submission eventually has status Failed
    And the failed submission eventually has the reason code SubmissionDeadlinePassed

  Scenario: The list of conferences that accept submissions leaves out conferences past their deadline
    Given an organizer is registered
    And a conference exists whose submission deadline ended an hour ago
    And another conference named "Open Conference" exists that is accepting submissions
    When an anonymous visitor lists the conferences with the status CallForSpeakers
    Then the conference list eventually shows exactly "Open Conference, Test Conference"
    When an anonymous visitor lists the conferences that accept submissions
    Then the conference list eventually shows exactly "Open Conference"

  Scenario: A conference whose deadline has not passed is in the list of conferences that accept submissions
    Given an organizer is registered
    And a conference exists whose submission deadline ends in an hour
    When an anonymous visitor lists the conferences that accept submissions
    Then the conference list eventually shows exactly "Test Conference"
