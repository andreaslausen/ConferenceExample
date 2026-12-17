Feature: Talk Co-Speakers

  A talk has one owner. The owner can invite other speakers as co-speakers (at most three, pending
  invitations count) and take them off again. An invited speaker is a co-speaker only once they accept;
  until then they appear nowhere on the talk. Co-speakers can see the talk, but only the owner may change,
  delete or submit it. When the talk is submitted, the conference receives a snapshot of everyone involved,
  that is of the owner and of the speakers who had accepted at that moment.

  Scenario: The owner invites a co-speaker
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker invites the other speaker as co-speaker
    Then the talk request succeeds with status 204
    And the talk has 0 co-speakers
    And the talk has 1 pending invitation

  Scenario: An invited speaker sees the invitation, but not the talk, until they accept
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker invites the other speaker as co-speaker
    Then the other speaker eventually sees an invitation to the talk titled "Introduction to DDD"
    And the other speaker is told about 1 invitation
    And the other speaker eventually no longer sees the talk in their talks
    And the other speaker cannot view the talk

  Scenario: An accepted invitation makes the speaker a co-speaker
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    When the other speaker accepts the invitation
    Then the talk request succeeds with status 204
    And the talk has 1 co-speaker
    And the talk has 0 pending invitations
    And the other speaker eventually sees the talk in their talks as a co-speaker
    And the other speaker can view the talk
    And the other speaker eventually has no invitations
    And the other speaker is told about 0 invitations

  Scenario: A declined invitation leaves the talk as it was
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    When the other speaker declines the invitation
    Then the talk request succeeds with status 204
    And the talk has 0 co-speakers
    And the talk has 0 pending invitations
    And the other speaker eventually has no invitations
    And the other speaker cannot view the talk
    When the other speaker accepts the invitation
    Then the talk request is rejected with status 404

  Scenario: A declined invitation can be renewed
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    And the other speaker has declined the invitation
    When the speaker invites the other speaker as co-speaker
    Then the talk request succeeds with status 204
    And the talk has 1 pending invitation

  Scenario: The owner withdraws an invitation
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    When the speaker withdraws the invitation of the other speaker
    Then the talk request succeeds with status 204
    And the talk has 0 pending invitations
    And the other speaker eventually has no invitations
    When the other speaker accepts the invitation
    Then the talk request is rejected with status 404
    And the talk has 0 co-speakers

  Scenario: Only the invited speaker can answer an invitation
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And 1 further speaker with a profile is registered
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    When further speaker 1 accepts the invitation
    Then the talk request is rejected with status 404
    When the speaker accepts the invitation
    Then the talk request is rejected with status 404
    And the talk has 0 co-speakers
    And the talk has 1 pending invitation

  Scenario: An invitation cannot be answered twice
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    And the other speaker has accepted the invitation
    When the other speaker accepts the invitation
    Then the talk request is rejected with status 404
    When the other speaker declines the invitation
    Then the talk request is rejected with status 404
    And the talk has 1 co-speaker

  Scenario: A co-speaker cannot change, delete or submit the talk
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    And the other speaker has accepted the invitation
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
    And the speaker has invited the other speaker as co-speaker
    And the other speaker has accepted the invitation
    When the other speaker tries to invite further speaker 1 as co-speaker
    Then the talk request is rejected with status 403
    When the other speaker tries to remove themselves as co-speaker
    Then the talk request is rejected with status 403

  Scenario: The owner removes a co-speaker
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    And the other speaker has accepted the invitation
    When the speaker removes the other speaker as co-speaker
    Then the talk request succeeds with status 204
    And the talk has 0 co-speakers
    And the other speaker eventually no longer sees the talk in their talks
    And the other speaker cannot view the talk

  Scenario: The owner cannot be their own co-speaker
    Given a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker invites themselves as co-speaker
    Then the talk request is rejected with status 409

  Scenario: The same speaker cannot be invited twice
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    When the speaker invites the other speaker as co-speaker
    Then the talk request is rejected with status 409
    And the talk has 1 pending invitation

  Scenario: A co-speaker cannot be invited again
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    And the other speaker has accepted the invitation
    When the speaker invites the other speaker as co-speaker
    Then the talk request is rejected with status 409
    And the talk has 1 co-speaker
    And the talk has 0 pending invitations

  Scenario: A talk has at most three co-speakers, pending invitations included
    Given a speaker is registered
    And the speaker has a profile
    And 4 further speakers with profiles are registered
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited further speaker 1 as co-speaker
    And further speaker 1 has accepted the invitation
    And the speaker has invited further speaker 2 as co-speaker
    And the speaker has invited further speaker 3 as co-speaker
    When the speaker invites further speaker 4 as co-speaker
    Then the talk request is rejected with status 409
    And the talk has 1 co-speaker
    And the talk has 2 pending invitations

  Scenario: A removed co-speaker frees a place
    Given a speaker is registered
    And the speaker has a profile
    And 4 further speakers with profiles are registered
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited further speaker 1 as co-speaker
    And further speaker 1 has accepted the invitation
    And the speaker has invited further speaker 2 as co-speaker
    And further speaker 2 has accepted the invitation
    And the speaker has invited further speaker 3 as co-speaker
    And further speaker 3 has accepted the invitation
    When the speaker removes further speaker 1 as co-speaker
    And the speaker invites further speaker 4 as co-speaker
    Then the talk request succeeds with status 204
    And the talk has 2 co-speakers
    And the talk has 1 pending invitation

  Scenario: A declined invitation frees a place
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And 3 further speakers with profiles are registered
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    And the speaker has invited further speaker 1 as co-speaker
    And the speaker has invited further speaker 2 as co-speaker
    And the other speaker has declined the invitation
    When the speaker invites further speaker 3 as co-speaker
    Then the talk request succeeds with status 204
    And the talk has 3 pending invitations

  Scenario: Only a speaker with a profile can be invited as co-speaker
    Given a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker invites a speaker without a profile as co-speaker
    Then the talk request is rejected with status 404
    And the refusal carries the error code "co-speaker-profile-not-found"
    And the talk has 0 pending invitations

  Scenario: A speaker who is neither co-speaker nor invited cannot be removed
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker removes the other speaker as co-speaker
    Then the talk request is rejected with status 409

  Scenario: Co-speakers and invitations of a deleted talk cannot be changed
    Given a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And 1 further speaker with a profile is registered
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    And the other speaker has accepted the invitation
    And the speaker has invited further speaker 1 as co-speaker
    When the speaker deletes the talk
    And the speaker removes the other speaker as co-speaker
    Then the talk request is rejected with status 409
    When the speaker invites the other speaker as co-speaker
    Then the talk request is rejected with status 409
    When further speaker 1 accepts the invitation
    Then the talk request is rejected with status 404

  Scenario: The conference receives the co-speakers who accepted with the submission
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
    And the conference has the talk with the speaker name "Jane Doe"
    And the conference has the talk with the co-speaker "John Smith" and biography "Another speaker biography."

  Scenario: An invited speaker is not part of the submission
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the conference has the talk with the speaker name "Jane Doe"
    And the conference has the talk without co-speakers

  Scenario: Accepting after the submission does not reach the submission
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the other speaker accepts the invitation
    Then the talk has 1 co-speaker
    And the conference has the talk without co-speakers

  Scenario: Later co-speaker changes do not reach an existing submission
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And 1 further speaker with a profile is registered
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    And the other speaker has accepted the invitation
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the speaker removes the other speaker as co-speaker
    And the speaker invites further speaker 1 as co-speaker
    And further speaker 1 accepts the invitation
    Then the talk request succeeds with status 204
    And the talk has 1 co-speaker
    And the conference still has the talk with exactly the co-speaker "John Smith"
