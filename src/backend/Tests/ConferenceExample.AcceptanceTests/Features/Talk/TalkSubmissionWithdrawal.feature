Feature: Withdrawing a talk submission

  A speaker can ask a conference for a submission back as long as the conference has not accepted
  the talk. The conference decides, so the request is only accepted at first and answered
  afterwards: the submission stays until then, and stays for good if the conference has accepted the
  talk. The talk itself always stays; once the conference has given the submission back, it drops it
  from its list, and the talk can be submitted there again. An accepted talk is part of the plan —
  and of the published program.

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
    Then the withdrawal is accepted with status 202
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
    Then the withdrawal is accepted with status 202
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
    Then the withdrawal is accepted with status 202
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

  Scenario: A withdrawal does not take out a talk the conference has accepted in the meantime
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    Given event delivery is down
    When the organizer accepts the talk
    And the speaker withdraws the submission
    Then the withdrawal is accepted with status 202
    When event delivery is restarted
    Then no events are waiting for delivery in the outbox
    And the conference still has the talk
    And the submission eventually has status Accepted
    And the submission is not awaiting withdrawal
    And the submission says that the withdrawal was refused

  Scenario: A withdrawal does not take out a talk that is in the published program meanwhile
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    Given event delivery is down
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    And the speaker withdraws the submission
    Then the withdrawal is accepted with status 202
    When event delivery is restarted
    Then no events are waiting for delivery in the outbox
    And the conference still has the talk
    And the submission eventually has status Accepted
    And the submission is not awaiting withdrawal
    And the talk has 1 submission

  Scenario: The speaker can ask again after the organizer has changed the decision
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    Given event delivery is down
    When the organizer accepts the talk
    And the speaker withdraws the submission
    And event delivery is restarted
    Then no events are waiting for delivery in the outbox
    And the submission eventually has status Accepted
    When the organizer rejects the talk
    Then the submission eventually has status Rejected
    And the submission says that the withdrawal was refused
    When the speaker withdraws the submission
    Then the withdrawal is accepted with status 202
    And the submission is eventually withdrawn
    And the conference eventually no longer has the talk

  Scenario: The submission stays until the conference has answered
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    Given the conference's answers to withdrawals are held back
    When the speaker withdraws the submission
    Then the submission is eventually awaiting withdrawal
    And the submission does not say that a withdrawal was refused
    When the speaker withdraws the submission
    Then the withdrawal is accepted with status 202
    When the speaker submits the talk to the conference again
    Then the submission is rejected with status 409
    When the conference's answers are let through
    Then the submission is eventually withdrawn
    And the outbox holds 1 "TalkWithdrawalRequestedEvent" event

  Scenario: A submission to a conference that does not exist can be withdrawn
    When the speaker submits the talk to a nonexistent conference
    Then the submission eventually has status Failed
    When the speaker withdraws the submission
    Then the withdrawal is accepted with status 202
    And the submission is eventually withdrawn

  Scenario: A decision that is projected at the same time as a withdrawal request is not lost
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    Given event delivery is down
    And the decision and the withdrawal request are projected at the same time
    When the organizer accepts the talk
    And the speaker withdraws the submission
    And event delivery is restarted
    Then no events are waiting for delivery in the outbox
    And both projections have met
    And the API logged failed deliveries as warnings only
    And the submission eventually has status Accepted
    And the submission is not awaiting withdrawal
    And the submission says that the withdrawal was refused

  Scenario: Delivering all events again does not apply an earlier submission's outcome to a new one
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    Then the submission eventually shows the time slot and the room "Main Hall"
    When the organizer rejects the talk
    Then the submission eventually has status Rejected
    When the speaker withdraws the submission
    Then the submission is eventually withdrawn
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When every event is delivered again
    Then no events are waiting for delivery in the outbox
    And the submission eventually has status Submitted
    And the submission has no time and room yet

  Scenario: A late decision on a withdrawn submission does not show up on the next one
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the conference has the talk with the speaker name "Jane Doe"
    Given only the delivery of domain events is down
    When the organizer rejects the talk
    And the speaker withdraws the submission
    Then no integration events are waiting for delivery
    And the conference eventually no longer has the talk
    When the speaker submits the talk to the conference
    Then the submission is accepted with status 202
    And the conference has the talk with the speaker name "Jane Doe"
    When event delivery is restarted
    Then no events are waiting for delivery in the outbox
    And the conference talks eventually show the talk "Introduction to DDD" as Submitted without a reason
    And the submission eventually has status Submitted

  Scenario: Delivering all events again does not take out a talk that was submitted again
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the speaker withdraws the submission
    Then the submission is eventually withdrawn
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When every event is delivered again
    Then no events are waiting for delivery in the outbox
    And the submission eventually has status Submitted
    And the submission is not awaiting withdrawal
    And the conference has the talk with the speaker name "Jane Doe"
