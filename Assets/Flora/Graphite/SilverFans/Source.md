# FLORA · Silver fans

Projection-space line expansion adapted from **Volumetric Lines URP**, © 2016 Johannes
Unterguggenberger. License: MIT, reproduced verbatim in LICENSE.txt. Source revision:
https://github.com/johannesugb/volumetriclinesunity/tree/3942256f78ce2d87d3b3ec06227be8b4ba276c9c/project/Assets/VolumetricLines/UniversalRenderPipeline/Shaders

The vertex stage adapts _SingleLineShader.hlsl (upstream blob ba90b2684f2d3ea83e1163f4999018926e1e2d41)
and SingleLine-TextureAdditive.shader (8b03fc430396f9a11013ef62a9ca93565ff2a934).
Based on the technique of Sebastien Hillaire; Unity port by Johannes Unterguggenberger,
with contributions acknowledged by the original author from Michael Probst, Mistale
and Lex Darlog (DRL).

FLORA implementation: a single ten-beam mesh carries both endpoints and fan IDs.
Aspect-correct homogeneous offsets avoid dividing by the camera plane. Analytic
anti-aliasing, soft shoulders, depth fade and musical envelopes are original to this
adaptation. No sample textures, scripts, demos, renderer extensions or paid packages
are installed. The stock FLORA controls drive the performance; Low quality and Reduce
Motion hide this layer, Waves toggles only the moving kick pulse. Tune the effect
under Nocturne / practicals → Silver fans / 10 beams.

