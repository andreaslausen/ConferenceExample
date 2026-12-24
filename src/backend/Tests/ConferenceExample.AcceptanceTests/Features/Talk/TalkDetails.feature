Feature: Talk Details

  Besides title, abstract and tags a talk can state the language it is held in (German or English),
  its level (beginner, intermediate or expert) and notes for the organizer. All three are optional.
  A submission freezes them with the rest of the talk. The organizer sees all of it; the public
  program shows language and level, but never the notes.

  Background:
    Given a speaker is registered
    And the speaker has a profile

  Scenario: A speaker creates a talk with language, level and notes
    When the speaker creates a talk titled "Introduction to DDD" with the language "English", the level "Intermediate" and the notes "Needs a projector."
    Then the talk request succeeds with status 201
    And the talk has the language "English", the level "Intermediate" and the notes "Needs a projector."

  Scenario: Language, level and notes are optional
    When the speaker creates a talk titled "Introduction to DDD" with the language "", the level "" and the notes ""
    Then the talk request succeeds with status 201
    And the talk has the language "", the level "" and the notes ""

  Scenario: A talk created without any of them has none
    Given the speaker has a talk titled "Introduction to DDD"
    Then the talk has the language "", the level "" and the notes ""

  Scenario Outline: Every language and level can be chosen
    When the speaker creates a talk titled "Introduction to DDD" with the language "<language>", the level "<level>" and the notes ""
    Then the talk has the language "<language>", the level "<level>" and the notes ""

    Examples:
      | language | level        |
      | German   | Beginner     |
      | English  | Intermediate |
      | German   | Expert       |

  Scenario: Editing a talk replaces language, level and notes as a whole
    Given the speaker has a talk titled "Introduction to DDD" with the language "German", the level "Beginner" and the notes "Early slot, please."
    When the speaker changes the details of the talk to the language "English", the level "Expert" and the notes "Second day, please."
    Then the talk request succeeds with status 204
    And the talk has the language "English", the level "Expert" and the notes "Second day, please."
    When the speaker changes the details of the talk to the language "", the level "" and the notes ""
    Then the talk has the language "", the level "" and the notes ""

  Scenario: Surrounding white space of the notes is dropped
    When the speaker creates a talk titled "Introduction to DDD" with the language "", the level "" and the notes "  Needs a projector.  "
    Then the talk has the language "", the level "" and the notes "Needs a projector."

  Scenario Outline: An unknown language or level is rejected
    When the speaker creates a talk titled "Introduction to DDD" with the language "<language>", the level "<level>" and the notes ""
    Then the talk request is rejected with status 400

    Examples:
      | language | level   |
      | French   |         |
      | german   |         |
      | 0        |         |
      |          | Wizard  |
      |          | expert  |
      |          | 2       |

  Scenario: The notes have at most 2000 characters
    When the speaker creates a talk titled "Introduction to DDD" with notes of 2001 characters
    Then the talk request is rejected with status 400
    When the speaker creates a talk titled "Introduction to DDD" with notes of 2000 characters
    Then the talk request succeeds with status 201

  Scenario: An invalid edit leaves the talk as it was
    Given the speaker has a talk titled "Introduction to DDD" with the language "German", the level "Beginner" and the notes "Early slot, please."
    When the speaker changes the details of the talk to the language "French", the level "Beginner" and the notes ""
    Then the talk request is rejected with status 400
    And the talk has the language "German", the level "Beginner" and the notes "Early slot, please."

  Scenario: A co-speaker sees language, level and notes read-only
    Given another speaker is registered
    And the other speaker has a profile
    And the speaker has a talk titled "Introduction to DDD" with the language "German", the level "Beginner" and the notes "Early slot, please."
    And the speaker has invited the other speaker as co-speaker
    And the other speaker has accepted the invitation
    Then the other speaker can view the talk with the language "German", the level "Beginner" and the notes "Early slot, please."

  Scenario: The organizer sees language, level and notes with the submission
    Given an organizer is registered
    And a conference exists
    And the speaker has a talk titled "Introduction to DDD" with the language "English", the level "Expert" and the notes "Needs a quiet room."
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the organizer sees the talk "Introduction to DDD" with the language "English", the level "Expert" and the notes "Needs a quiet room."

  Scenario: A talk without details is submitted without them
    Given an organizer is registered
    And a conference exists
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the organizer sees the talk "Introduction to DDD" with the language "", the level "" and the notes ""

  Scenario: Later changes do not reach an existing submission
    Given an organizer is registered
    And a conference exists
    And the speaker has a talk titled "Introduction to DDD" with the language "English", the level "Expert" and the notes "Needs a quiet room."
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the speaker changes the details of the talk to the language "German", the level "Beginner" and the notes "Changed my mind."
    Then the talk has the language "German", the level "Beginner" and the notes "Changed my mind."
    And the organizer sees the talk "Introduction to DDD" with the language "English", the level "Expert" and the notes "Needs a quiet room."

  Scenario: A new submission carries the details of that moment
    Given an organizer is registered
    And a conference exists
    And the speaker has a talk titled "Introduction to DDD" with the language "English", the level "Expert" and the notes "Needs a quiet room."
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the speaker withdraws the submission
    Then the submission is eventually withdrawn
    When the speaker changes the details of the talk to the language "German", the level "Beginner" and the notes "Changed my mind."
    And the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the organizer sees the talk "Introduction to DDD" with the language "German", the level "Beginner" and the notes "Changed my mind."

  Scenario: Another organizer does not see the talk
    Given an organizer is registered
    And another organizer is registered
    And a conference exists
    And the speaker has a talk titled "Introduction to DDD" with the language "English", the level "Expert" and the notes "Needs a quiet room."
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the other organizer tries to list the conference talks
    Then the talk request is rejected with status 404

  Scenario: The public program shows language and level but never the notes
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And the speaker has a talk titled "Introduction to DDD" with the language "English", the level "Intermediate" and the notes "Needs a quiet room."
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    Then the public program shows the talk "Introduction to DDD" in the language "English" at the level "Intermediate"
    And the public program does not reveal the notes "Needs a quiet room."

  Scenario: The speaker's own view of the submission does not repeat the notes
    Given an organizer is registered
    And a conference exists
    And the speaker has a talk titled "Introduction to DDD" with the language "English", the level "Intermediate" and the notes "Needs a quiet room."
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    And the speaker's submissions of the talk do not reveal the notes "Needs a quiet room."

  Scenario: The public program shows no language or level for a talk without them
    Given an organizer is registered
    And a conference exists
    And the organizer has added the room "Main Hall" to the conference
    And the speaker has a talk titled "Introduction to DDD"
    When the speaker submits the talk to the conference
    Then the submission eventually has status Submitted
    When the organizer accepts the talk and schedules it in the room "Main Hall"
    And the organizer publishes the program
    Then the public program shows the talk "Introduction to DDD" in the language "" at the level ""
    And the public program does not reveal the company or the links of the speaker
