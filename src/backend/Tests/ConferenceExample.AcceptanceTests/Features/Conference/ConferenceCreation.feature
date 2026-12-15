Feature: Conference Creation

  Only the name of a conference is required. Dates, venue and address can be added later, so an
  organizer can create a conference before any of them is known.

  Scenario: An organizer creates a conference with only a name
    Given an organizer is registered
    When the organizer creates a conference named "Name Only Conference" without any other details
    Then the conference is created
    And the conference details eventually show "Name Only Conference" without dates, venue and address

  Scenario: An organizer creates a conference with a venue but without dates or address
    Given an organizer is registered
    When the organizer creates a conference named "Venue Only Conference" at the venue "City Hall"
    Then the conference is created
    And the conference details eventually show "Venue Only Conference" at the venue "City Hall" without dates

  Scenario: A conference cannot be created without a name
    Given an organizer is registered
    When the organizer creates a conference with the name "   "
    Then the conference request fails with status 400

  Scenario: A conference cannot be created with a start date but no end date
    Given an organizer is registered
    When the organizer creates a conference named "Half Dated Conference" that starts next month but has no end
    Then the conference request fails with status 400

  Scenario: A conference cannot be created with an end date before its start date
    Given an organizer is registered
    When the organizer creates a conference named "Backwards Conference" that ends before it starts
    Then the conference request fails with status 400

  Scenario: A conference cannot be updated with an end date before its start date
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer updates the conference so that it ends before it starts
    Then the conference request fails with status 400

  Scenario: A conference cannot be updated with a start date but no end date
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer updates the conference so that it starts but has no end
    Then the conference request fails with status 400

  Scenario: A conference cannot be updated with an end date but no start date
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer updates the conference so that it ends but has no start
    Then the conference request fails with status 400

  Scenario: The dates of a conference can be removed again
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer removes both dates of the conference
    Then the conference details eventually show "Test Conference" at the venue "Test Location" without dates

  Scenario: A conference without details cannot open the call for speakers
    Given an organizer is registered
    When the organizer creates a conference named "Name Only Conference" without any other details
    And the organizer defines the talk type "Session" for the conference
    And the organizer opens the call for speakers
    Then the conference request fails with status 409
