Feature: Conference Program

  The public program lists every accepted and scheduled talk of a conference with all the
  speakers involved: the owner and the co-speakers frozen into the submission.

  Scenario: The program shows the co-speakers of a scheduled talk
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has added the other speaker as co-speaker
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    Then the public program lists the talk "Introduction to DDD" by "Jane Doe" with the co-speakers "John Smith"

  Scenario: The program shows a talk without co-speakers with an empty co-speaker list
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    Then the public program lists the talk "Introduction to DDD" by "Jane Doe" without co-speakers
