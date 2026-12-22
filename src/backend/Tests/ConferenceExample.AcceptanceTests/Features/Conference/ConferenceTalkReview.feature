Feature: Conference Talk Review

  The organizer can rate each submission with one to five stars and add an internal comment. Both
  are the organizer's own working notes: only organizers of the conference see them, the speaker
  never does. A review replaces the previous one as a whole, it has no effect on the decision, and
  it stays possible after the program is published. The organizer's list of submissions can be
  narrowed to a minimum rating and sorted by rating.

  Background:
    Given an organizer is registered
    And a conference exists
    And a speaker is registered
    And the speaker has a profile

  Scenario: The organizer rates a submission and adds a comment
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer reviews the talk with 4 stars and the comment "Strong abstract, speaker is new."
    Then the conference talks eventually show the talk "Introduction to DDD" with 4 stars and the comment "Strong abstract, speaker is new."

  Scenario: A talk has no review until the organizer gives one
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the conference talks eventually show the talk "Introduction to DDD" without a review

  Scenario: A rating does not need a comment
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rates the talk with 2 stars
    Then the conference talks eventually show the talk "Introduction to DDD" with 2 stars and no comment

  Scenario: A comment does not need a rating
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer comments on the talk "Ask about the demo."
    Then the conference talks eventually show the talk "Introduction to DDD" with no rating and the comment "Ask about the demo."

  Scenario: A new review replaces the previous one
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer reviews the talk with 2 stars and the comment "Too basic."
    Then the conference talks eventually show the talk "Introduction to DDD" with 2 stars and the comment "Too basic."
    When the organizer reviews the talk with 5 stars and the comment "Much better after the call."
    Then the conference talks eventually show the talk "Introduction to DDD" with 5 stars and the comment "Much better after the call."
    When the organizer rates the talk with 3 stars
    Then the conference talks eventually show the talk "Introduction to DDD" with 3 stars and no comment

  Scenario: The organizer takes the review back
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer reviews the talk with 4 stars and the comment "Strong abstract."
    Then the conference talks eventually show the talk "Introduction to DDD" with 4 stars and the comment "Strong abstract."
    When the organizer takes the review of the talk back
    Then the conference talks eventually show the talk "Introduction to DDD" without a review

  Scenario: White space around the comment is dropped and a blank comment counts as none
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer reviews the talk with 4 stars and the comment "   Worth a closer look.   "
    Then the conference talks eventually show the talk "Introduction to DDD" with 4 stars and the comment "Worth a closer look."
    When the organizer reviews the talk with 4 stars and the comment "    "
    Then the conference talks eventually show the talk "Introduction to DDD" with 4 stars and no comment

  Scenario: A comment of 2000 characters is accepted
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer reviews the talk with 3 stars and a comment of 2000 characters
    Then the conference talks eventually show the talk "Introduction to DDD" with 3 stars and a comment of 2000 characters

  Scenario: A comment of more than 2000 characters is refused
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer tries to review the talk with 3 stars and a comment of 2001 characters
    Then the conference request fails with status 400
    And the conference talks eventually show the talk "Introduction to DDD" without a review

  Scenario Outline: A rating outside one to five stars is refused
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer tries to rate the talk with <stars> stars
    Then the conference request fails with status 400
    And the conference talks eventually show the talk "Introduction to DDD" without a review

    Examples:
      | stars |
      | 0     |
      | 6     |
      | -1    |

  Scenario: The review does not change the decision
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rejects the talk
    And the organizer reviews the talk with 1 stars and the comment "Not a fit."
    Then the conference talks eventually show the talk "Introduction to DDD" as Rejected without a reason
    And the conference talks eventually show the talk "Introduction to DDD" with 1 stars and the comment "Not a fit."

  Scenario: A decision does not change the review
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer reviews the talk with 5 stars and the comment "Great."
    And the organizer accepts the talk
    Then the conference talks eventually show the talk "Introduction to DDD" as Accepted without a reason
    And the conference talks eventually show the talk "Introduction to DDD" with 5 stars and the comment "Great."

  Scenario: The speaker never sees the review
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer reviews the talk with 4 stars and the comment "Internal: the speaker was late last year."
    Then the conference talks eventually show the talk "Introduction to DDD" with 4 stars and the comment "Internal: the speaker was late last year."
    And the speaker's submissions of the talk do not mention the review
    And the list of the speaker's talks does not mention the review
    And the submission document in the database does not mention the review

  Scenario: A co-speaker never sees the review
    Given another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    And the other speaker has accepted the invitation
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer reviews the talk with 4 stars and the comment "Internal note."
    Then the conference talks eventually show the talk "Introduction to DDD" with 4 stars and the comment "Internal note."
    And the other speaker's submissions of the talk do not mention the review

  Scenario: The review is not part of the public program
    Given the organizer has added the room "Main Hall" to the conference
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer reviews the talk with 5 stars and the comment "Internal note."
    And the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    Then the public program lists the talk "Introduction to DDD" by "Jane Doe" without co-speakers
    And the public program does not mention the review

  Scenario: The organizer can still review a submission after the program was published
    Given the organizer has added the room "Main Hall" to the conference
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    And the organizer reviews the talk with 5 stars and the comment "Keynote material."
    Then the conference talks eventually show the talk "Introduction to DDD" with 5 stars and the comment "Keynote material."

  Scenario: Another organizer cannot review a submission of the conference
    Given another organizer is registered
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the other organizer tries to review the talk with 5 stars
    Then the conference request fails with status 404
    And the conference talks eventually show the talk "Introduction to DDD" without a review

  Scenario: Another organizer cannot read the review
    Given another organizer is registered
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer reviews the talk with 5 stars and the comment "Internal note."
    Then the conference talks eventually show the talk "Introduction to DDD" with 5 stars and the comment "Internal note."
    When the other organizer requests "/talks" of the conference
    Then the conference request fails with status 404

  Scenario: A speaker cannot review a submission
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the speaker tries to review the talk with 5 stars
    Then the conference request fails with status 403

  Scenario: A talk that is not part of the conference cannot be reviewed
    When the organizer tries to review a talk that is not part of the conference
    Then the conference request fails with status 404

  Scenario: The organizer sorts and narrows the submissions by rating
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rates the talk with 3 stars
    Given the speaker has a talk titled "Event Sourcing in Practice"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rates the talk with 5 stars
    Given the speaker has a talk titled "Unrated Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    Given the speaker has a talk titled "Weak Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rates the talk with 1 stars
    Then the organizer eventually sees the conference talks listing "Introduction to DDD, Event Sourcing in Practice, Unrated Talk, Weak Talk"
    And the organizer eventually sees the conference talks sorted by rating listing "Event Sourcing in Practice, Introduction to DDD, Weak Talk, Unrated Talk"
    And the organizer eventually sees the conference talks with at least 3 stars listing "Introduction to DDD, Event Sourcing in Practice"
    And the organizer eventually sees the conference talks with at least 5 stars listing "Event Sourcing in Practice"
    And the organizer eventually sees the conference talks with at least 1 stars listing "Introduction to DDD, Event Sourcing in Practice, Weak Talk"

  Scenario: The organizer combines the rating with the status
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rates the talk with 4 stars
    And the organizer accepts the talk
    Given the speaker has a talk titled "Event Sourcing in Practice"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer rates the talk with 5 stars
    Then the organizer eventually sees the conference talks with the status Accepted and at least 4 stars listing "Introduction to DDD"
    And the organizer eventually sees the conference talks with the status Submitted and at least 4 stars listing "Event Sourcing in Practice"
    And the organizer eventually sees the conference talks with the status Rejected and at least 1 stars listing ""

  Scenario Outline: The list of submissions refuses an unknown filter
    When the organizer tries to list the conference talks with the query "<query>"
    Then the conference request fails with status 400

    Examples:
      | query            |
      | status=Done      |
      | status=7         |
      | minRating=0      |
      | minRating=6      |
      | sort=popularity  |
