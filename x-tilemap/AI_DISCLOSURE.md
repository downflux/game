---
disclosure-default: ai-assisted
models-used:
  - gemini-hydrogen
providers:
  - Google
scope: |
  Code, comments, and Markdown files are authored by human(s). AI was used for
  consultation (e.g. in the form of Google searches).
last-updated: 2026-12-21
---

AI Disclosure
----

This repository follows the [ai-disclosure
convention](https://github.com/ggfevans/ai-disclosure). See per-file headers for
overrides.

This repository has used AI for some aspects of development. Below is a
representative example of the ways in which AI has been used.

## Consultation

```
Consider ${IMAGE}. This is a Perlin-generated 2D grid representing terraces of
different heights. I want to create transitions between the orange and green
terraces. I am considering breaking up the transitions into three parts -- two
"sides" of a ramp which will be pregenerated and locked at specific heights, and
a middle region which will be filled with a flood algorithm to smoothly
transition between the heights of the remaining mutable cells. What canonical
approaches to this problem exist?

> To implement procedural ramps that blend seamlessly between terraces, I would
> use Wave Function Collapse (WFC) combined with a Dijkstra/Breadth-First Search
> (BFS) distance field to interpolate the height deltas. [...]
```

```
Consider ${IMAGE}. This 2D grid has some burrs and divots that I want to smooth
out. What are some ways that I can approach this problem? Would a box blur
algorithm be appropriate?

> [...] Consider Cellular Automata (mode filter) instead [...]
```
