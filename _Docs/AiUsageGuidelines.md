# AI Usage Guidelines

## Nae

- It is strictly prohibited to use generative AI to:
  - Generate "art", even for prototypes. Shitty programmer art is encouraged for this purpose instead.
    - no AI 3d models
    - no AI images/sprites/textures
    - no AI audio/music/sfx
    - no AI text dialogs
  - Generate these .md documentations such as the one you're reading right now, these should be written by humans and reviewed by people made out of flesh and bones.
- It is disencouraged, but allowed under certain conditions (such as prototyping and boilerplate) to:
  - Copy and paste AI generated code without modifying or thorouglhy checking as long as you include this crystal clear disclaimer at the top:

  ```cs
        /*
    *   202608231454 (YMDHM)
    *   DISCLAIMER: CLANKER GENERATED/MODIFIED/ASSISTED. POTENTIALLY SLOPPY CODE.
    *   AGENT: CLAUDE.AI SONNET 5 (whatever you're using)
    */
  ```

## Aye

- It is allowed to use LLMs to:
  - Refactor code
  - Fix bugs, or at least try to
  - Write boilerplate code
  - Fix typos and inconsistencies
  - Use the outputs of `code_extractor.py` to code review it
  - Generate mockup data
  - Structure data models and DTOs
  - Write commit messages
  - Implement new features, expand upon existing features, as long as the source of creativity is human-driven.

## Summary

- Creativity, art, documentation, revision -> Human
- Technical implementations, chores -> AI allowed.
