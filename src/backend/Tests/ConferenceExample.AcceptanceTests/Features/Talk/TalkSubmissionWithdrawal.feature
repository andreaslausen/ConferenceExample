Feature: Withdrawing a talk submission

  A speaker can take a submission back from a conference as long as the conference has not accepted
  the talk. The talk itself stays; the conference drops the submission from its list, and the talk
  can be submitted there again. Once the conference has accepted the talk it is part of the plan —
  and of the published program — and stays.

  Background:
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"

  Scenario: A submitted talk can be withdrawn
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the conference has the talk with the speaker name "Jane Doe"
    When the speaker withdraws the submission
    Then the withdrawal succeeds with status 204
    And the submission is eventually withdrawn
    And the conference eventually no longer has the talk
    And the talk is stored titled "Introduction to DDD" with abstract "An overview of Domain-Driven Design"

  Scenario: A withdrawn talk can be submitted again
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the speaker withdraws the submission
    Then the submission is eventually withdrawn
    And the conference eventually no longer has the talk
    When the speaker submits the talk to the conference
    Then the submission is accepted with status 202
    And the submission eventually has status Submitted
    And the conference has the talk with the speaker name "Jane Doe"
    And the talk has 1 submission

  Scenario: A submission the conference turned away can be withdrawn and submitted again later
    Given another conference named "Draft Conference" exists that is not yet accepting submissions
    When the speaker submits the talk to the conference
    Then the submission eventually has status Failed
    When the speaker withdraws the submission
    Then the withdrawal succeeds with status 204
    And the submission is eventually withdrawn
    When the organizer opens the call for speakers
    And the speaker submits the talk to the conference
    Then the submission is accepted with status 202
    And the submission eventually has status Submitted
    And the conference has the talk with the speaker name "Jane Doe"

  Scenario: A rejected submission can be withdrawn
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rejects the talk
    Then the submission eventually has status Rejected
    When the speaker withdraws the submission
    Then the withdrawal succeeds with status 204
    And the submission is eventually withdrawn
    And the conference eventually no longer has the talk

  Scenario: An accepted talk cannot be withdrawn
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk
    Then the submission eventually has status Accepted
    When the speaker withdraws the submission
    Then the withdrawal is refused with status 409
    And the refusal carries the error code "submission-accepted"
    And the submission eventually has status Accepted
    And the conference still has the talk

  Scenario: A talk in the published program cannot be withdrawn
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    Then the talk is eventually part of a published program
    When the speaker withdraws the submission
    Then the withdrawal is refused with status 409
    And the withdrawal is refused because the program is published
    And the refusal carries the error code "talk-in-published-program"
    And the conference still has the talk

  Scenario: Only the owner can withdraw a submission
    Given another speaker is registered
    And the other speaker has a profile
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the other speaker tries to withdraw the submission
    Then the withdrawal is refused with status 404
    And the conference still has the talk

  Scenario: A co-speaker cannot withdraw a submission
    Given another speaker is registered
    And the other speaker has a profile
    And the speaker has invited the other speaker as co-speaker
    And the other speaker has accepted the invitation
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the other speaker tries to withdraw the submission
    Then the withdrawal is refused with status 403
    And the conference still has the talk

  Scenario: A talk that was not submitted to the conference has nothing to withdraw
    When the speaker tries to withdraw a submission to a conference the talk was not submitted to
    Then the withdrawal is refused with status 404
