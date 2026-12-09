Feature: Talk Co-Speakers

  A talk has one owner. The owner can add other speakers as co-speakers (at most three) and
  remove them again. Co-speakers can see the talk, but only the owner may change, delete or
  submit it. When the talk is submitted, the conference receives a snapshot of everyone involved.

  Scenario: The owner adds a co-speaker
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker adds the other speaker as co-speaker
    Then the talk request succeeds with status 204
    And the talk has 1 co-speaker

  Scenario: A co-speaker sees the talk in their talks
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker adds the other speaker as co-speaker
    Then the other speaker eventually sees the talk in their talks as a co-speaker
    And the other speaker can view the talk

  Scenario: A co-speaker cannot change, delete or submit the talk
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has added the other speaker as co-speaker
    When the other speaker tries to rename the talk to "Something Else Entirely"
    Then the talk request is rejected with status 403
    When the other speaker tries to delete the talk
    Then the talk request is rejected with status 403
    When the other speaker tries to submit the talk to the conference
    Then the talk request is rejected with status 403

  Scenario: A co-speaker cannot manage co-speakers
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And 1 further speaker with a profile is registered
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has added the other speaker as co-speaker
    When the other speaker tries to add further speaker 1 as co-speaker
    Then the talk request is rejected with status 403
    When the other speaker tries to remove themselves as co-speaker
    Then the talk request is rejected with status 403

  Scenario: The owner removes a co-speaker
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has added the other speaker as co-speaker
    When the speaker removes the other speaker as co-speaker
    Then the talk request succeeds with status 204
    And the talk has 0 co-speakers
    And the other speaker eventually no longer sees the talk in their talks
    And the other speaker cannot view the talk

  Scenario: The owner cannot be their own co-speaker
    Given a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker adds themselves as co-speaker
    Then the talk request is rejected with status 409

  Scenario: The same speaker cannot be added as co-speaker twice
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has added the other speaker as co-speaker
    When the speaker adds the other speaker as co-speaker
    Then the talk request is rejected with status 409
    And the talk has 1 co-speaker

  Scenario: A talk has at most three co-speakers
    Given a speaker is registered
    And the speaker has a profile
    And 4 further speakers with profiles are registered
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has added further speaker 1 as co-speaker
    And the speaker has added further speaker 2 as co-speaker
    And the speaker has added further speaker 3 as co-speaker
    When the speaker adds further speaker 4 as co-speaker
    Then the talk request is rejected with status 409
    And the talk has 3 co-speakers

  Scenario: A removed co-speaker frees a place
    Given a speaker is registered
    And the speaker has a profile
    And 4 further speakers with profiles are registered
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has added further speaker 1 as co-speaker
    And the speaker has added further speaker 2 as co-speaker
    And the speaker has added further speaker 3 as co-speaker
    When the speaker removes further speaker 1 as co-speaker
    And the speaker adds further speaker 4 as co-speaker
    Then the talk request succeeds with status 204
    And the talk has 3 co-speakers

  Scenario: Only a speaker with a profile can be added as co-speaker
    Given a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker adds a speaker without a profile as co-speaker
    Then the talk request is rejected with status 404
    And the talk has 0 co-speakers

  Scenario: A speaker who is not a co-speaker cannot be removed
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker removes the other speaker as co-speaker
    Then the talk request is rejected with status 409

  Scenario: Co-speakers of a deleted talk cannot be changed
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has added the other speaker as co-speaker
    When the speaker deletes the talk
    And the speaker removes the other speaker as co-speaker
    Then the talk request is rejected with status 409
    When the speaker adds the other speaker as co-speaker
    Then the talk request is rejected with status 409

  Scenario: The conference receives the co-speakers with the submission
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has added the other speaker as co-speaker
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the conference has the talk with the speaker name "Jane Doe"
    And the conference has the talk with the co-speaker "John Smith" and biography "Another speaker biography."

  Scenario: Later co-speaker changes do not reach an existing submission
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And 1 further speaker with a profile is registered
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has added the other speaker as co-speaker
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the speaker removes the other speaker as co-speaker
    And the speaker adds further speaker 1 as co-speaker
    Then the talk request succeeds with status 204
    And the talk has 1 co-speaker
    And the conference still has the talk with exactly the co-speaker "John Smith"
