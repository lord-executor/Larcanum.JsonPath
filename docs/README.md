# Documentation

Generally speaking, documentation in a software project comes in different varieties based on contextual factors like who is most likely to actually need that type of documentation.

- Code comments which are, of course, directly in the code in the form of XML comments or inline comments.
  - Code comments should generally document _why_ the code is doing things, not _how_. If the _how_ is not clear enough, then the code should be refactored to **make** it clear. The _why_ on the other hand is a completely different topic. There might be technical restrictions that make it difficult to understand why the code works in a particular way or weird interactions between UI elements that may seem obtuse.
  - Whenever possible, code comments should refer to external artifacts like tickets and specifications with a link to provide additional context and tracablilty.
- Several README files, like the project root README or this one, deployed at different levels in the folder structure that provide context for an entire subtree.
- High-level conceptual documentation lives in this "docs" directory and is further subdivided with the [structure](#structure) below.

## Structure

The desired structure of the repository's "docs" directory looks like this

- `docs/`
  - `styleguide/`
    - `general.md`
    - `blazor.md`
    - `javascript.md`
    - `css.md`
  - `concepts/` - Conceptual documentation that explain the broader design and inner workings of an area of the code.
    - Subdirectories group the documentation by topic.
  - `cookbook/` - The cookbook contains small self-contained guides on certain topics that are fairly concrete examples for how to actually do something in the project.
    - Subdirectories group the documentation by topic.
  - `adr/` - _Any Decision Records_ in the form of [ADRs](https://adr.github.io) are tracked here.
    - `decisions/`
    - `archive/`