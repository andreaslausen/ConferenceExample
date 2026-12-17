Feature: Conference Program

  The public program lists every accepted and scheduled talk of a conference with all the
  speakers involved: the owner and the co-speakers frozen into the submission, with the talk's
  type, tags and abstract. It becomes public when the organizer publishes it; before that it is
  empty, and it never lists talks that were not accepted.

  Scenario: The program shows the co-speakers of a scheduled talk
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    And the speaker has invited the other speaker as co-speaker
    And the other speaker has accepted the invitation
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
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
    And the organizer publishes the program
    Then the public program lists the talk "Introduction to DDD" by "Jane Doe" without co-speakers

  Scenario: The program stays empty until it is published
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    Then the public program is empty although the talk "Introduction to DDD" is scheduled
    When the organizer publishes the program
    Then the public program lists the talk "Introduction to DDD" by "Jane Doe" without co-speakers

  Scenario: The program does not list a talk that was rejected
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    And the speaker has a talk titled "Rejected Talk"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer rejects the talk
    Given the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    Then the public program lists the talk "Introduction to DDD" by "Jane Doe" without co-speakers
    And the public program does not list the talk "Rejected Talk"

  Scenario: The program shows type, tags and abstract of a talk
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    When the speaker creates a talk titled "Introduction to DDD" with abstract "Bounded contexts and aggregates in practice" tagged "ddd" and "architecture"
    And the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    Then the public program shows the talk "Introduction to DDD" of type "Session" with abstract "Bounded contexts and aggregates in practice" and the tags "ddd, architecture"

  Scenario: A co-speaker added after the submission is not part of the program
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And a speaker is registered
    And the speaker has a profile
    And another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the speaker invites the other speaker as co-speaker
    And the other speaker accepts the invitation
    Then the talk has 1 co-speaker
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    Then the public program lists the talk "Introduction to DDD" by "Jane Doe" without co-speakers
