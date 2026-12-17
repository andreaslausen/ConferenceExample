Feature: Conference Queries

  The conference queries read from read models, which are projected asynchronously from the
  conference's events. Draft conferences are only visible to their organizer, and the schedule,
  the submitted talks and the rooms are reserved for the organizer who created the conference.

  Scenario: The organizer sees the details of a conference
    Given an organizer is registered
    And a conference exists
    When the organizer requests the conference details
    Then the conference details eventually show the conference "Test Conference" at "Test Location" with status CallForSpeakers and 1 talk type

  Scenario: A draft conference is only visible to its organizer
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    And a speaker is registered
    When the speaker requests the conference details
    Then the conference request fails with status 404
    When the organizer requests the conference details
    Then the conference details eventually show the conference "Test Conference" at "Test Location" with status Draft and 1 talk type

  Scenario: The program of a draft conference is not found
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When an anonymous visitor requests the program of the conference
    Then the conference request fails with status 404

  Scenario: The conference list can be limited to the conferences that accept submissions
    Given an organizer is registered
    And a conference exists
    And the organizer closes the call for speakers
    And another conference named "Open Conference" exists that is accepting submissions
    When an anonymous visitor lists the conferences with the status CallForSpeakers
    Then the conference list eventually shows exactly "Open Conference"

  Scenario: A status that does not exist is refused in the conference list
    When an anonymous visitor lists the conferences with the status Nonsense
    Then the conference request fails with status 400

  Scenario Outline: A conference that does not exist is not found
    Given an organizer is registered
    When the organizer requests "<resource>" of a conference that does not exist
    Then the conference request fails with status 404

    Examples:
      | resource    |
      |             |
      | /talk-types |
      | /rooms      |
      | /schedule   |
      | /talks      |
      | /program    |

  Scenario: The conference lists its talk types
    Given an organizer is registered
    And a conference exists
    Then the conference offers the talk type "Session" of 30 minutes

  Scenario Outline: Another organizer cannot tell that a conference's private resources exist
    Given an organizer is registered
    And a conference exists
    And another organizer is registered
    When the other organizer requests "<resource>" of the conference
    Then the conference request fails with status 404

    Examples:
      | resource  |
      | /rooms    |
      | /schedule |
      | /talks    |

  Scenario: The counts in the conference details follow the submitted talks
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    Then the conference details eventually show 0 talks of which 0 are accepted and 0 are unscheduled
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the conference details eventually show 1 talk of which 0 are accepted and 0 are unscheduled
    When the organizer accepts the talk
    Then the conference details eventually show 1 talk of which 1 are accepted and 1 are unscheduled

  Scenario: A scheduled talk appears in the schedule, the talk list and the program
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the organizer has added the room "Main Hall" to the conference
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    And the organizer schedules the talk in the room "Main Hall"
    And the organizer publishes the program
    Then the conference program eventually shows the talk "Introduction to DDD" in the room "Main Hall"
    And the conference schedule shows the talk "Introduction to DDD" as Accepted in the room "Main Hall"
    And the conference talks list the talk "Introduction to DDD" by "Jane Doe"
    And the conference details eventually show 1 talk of which 1 are accepted and 0 are unscheduled

  Scenario: The organizer sees what the speaker submitted
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    And the other speaker has accepted the invitation
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the conference talks show the talk "Introduction to DDD" of type "Session" with abstract "An overview of Domain-Driven Design" by the speaker with biography "Test speaker biography."
    And the conference talks show the co-speaker "John Smith" with biography "Another speaker biography."
