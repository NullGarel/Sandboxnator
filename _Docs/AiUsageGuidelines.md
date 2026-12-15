# AI Usage Guidelines

## Nae

- It is strictly prohibited to use generative AI to:
  - Generate "art", even for prototypes. Shitty programmer art is encouraged for this purpose instead.
    - no AI 3d models
    - no AI images/sprites/textures
    - no AI audio/music/sfx
    - no AI text dialogs
  - Generate these .md documentations such as the one you're reading right now, these should be written by humans and reviewed by people made out of flesh and bones (they can be FORMATTED by AI, but not WRITTEN by AI).

## Grey area

- Provisory lazily copy pasted AI generated workarounds were marked with:

  ```cs
        /*
    *   202608231454 (YMDHM)
    *   DISCLAIMER: CLANKER GENERATED/MODIFIED/ASSISTED. POTENTIALLY SLOPPY CODE.
    *   AGENT: CLAUDE.AI SONNET 5 (whatever you're using)
    */
  ```

  - And after those same lazily copypasted AI workarounds were carefully read and analyzed:

  ```cs
    //Human reviewed*  
  ```

  - If they were edited by a human, the top comment was entirely removed.

## Aye

- It is allowed to use LLMs to:
  - Refactor code
  - Fix bugs, or at least try to
  - Write boilerplate code
  - Fix typos and inconsistencies
  - Use the outputs of `code_extractor.py` to code review it
  - Generate mockup data
  - Structure data models and DTOs
