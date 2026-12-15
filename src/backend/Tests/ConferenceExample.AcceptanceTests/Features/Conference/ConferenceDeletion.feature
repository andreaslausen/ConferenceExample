Feature: Conference Deletion

  An organizer can delete a conference they created, but only as long as it is still a draft and
  no talk has been submitted to it. Once speakers have been invited, the conference stays.

  Scenario: An organizer deletes a draft conference
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer deletes the conference
    Then the conference is deleted
    And the conference eventually no longer exists

  Scenario: A conference whose call for speakers is open cannot be deleted
    Given an organizer is registered
    And a conference exists
    When the organizer deletes the conference
    Then the conference request fails with status 409
    And the conference still exists with status CallForSpeakers

  Scenario: A conference that has received a talk cannot be deleted
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer deletes the conference
    Then the conference request fails with status 409
    And the conference still exists with status CallForSpeakers

  Scenario: A conference can only be deleted once
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer deletes the conference
    Then the conference is deleted
    When the organizer deletes the conference again
    Then the conference request fails with status 404

  Scenario: Another organizer cannot delete the conference
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    And another organizer is registered
    When the other organizer deletes the conference
    Then the conference request fails with status 404
    And the conference still exists with status Draft

  Scenario: A speaker cannot delete a conference
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    And a speaker is registered
    When the speaker deletes the conference
    Then the conference request fails with status 403
    And the conference still exists with status Draft

  Scenario: A conference that does not exist cannot be deleted
    Given an organizer is registered
    When the organizer deletes a conference that does not exist
    Then the conference request fails with status 404

  Scenario: A deleted conference can no longer be changed
    Given an organizer is registered
    And a conference exists that is not yet accepting submissions
    When the organizer deletes the conference
    Then the conference is deleted
    When the organizer renames the conference to "Too Late"
    Then the conference request fails with status 404
