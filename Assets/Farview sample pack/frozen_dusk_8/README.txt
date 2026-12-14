frozen_dusk_8 - made with Farview 1.7.3

Layers, far to near (draw them in this order):
  layers/00_sky.png                 320x180    scroll 0     
  layers/01_clouds-far.png          640x180    scroll 0.02  autoscroll 1.5 px/s
  layers/02_clouds.png              640x180    scroll 0.04  autoscroll 3 px/s
  layers/03_peaks-far.png           640x180    scroll 0.08  
  layers/04_peaks-near.png          640x180    scroll 0.215 
  layers/05_pines-far.png           640x180    scroll 0.413 
  layers/06_snow-mid.png            640x180    scroll 0.644 
  layers/07_snow-near.png           640x180    scroll 0.9   
  layers/08_snowfall.png            640x180    scroll 1.15  autoscroll 6 px/s

View size: 320x180 pixels. Every layer except the sky repeats
seamlessly left and right.

scroll is how fast a layer moves compared with the camera: 0 stays fixed to
the screen, 1 moves with the world. autoscroll is a steady drift in pixels
per second (clouds, snow, embers).

Godot 4.3 or later
  Copy this whole folder to res://backdrops/frozen_dusk_8/ and open
  godot/frozen_dusk_8.tscn. It is a Node2D with one Parallax2D per layer.
  Instance it in your level. If you put the folder elsewhere, fix the
  texture paths at the top of the .tscn file.
  If your game window is more than twice as wide as a layer you will see
  the layer end: raise repeat_times on each Parallax2D, or export wider
  layers from Farview. The sky is exactly one view wide, so make the view
  size in Farview match your game viewport or you will see it repeat.
  Layers scroll sideways only; they stay put when the camera moves up or
  down (scroll_scale y is 0). Change that on a node if you want it to.

Unity
  1. Import the PNGs with Filter Mode = Point, Compression = None and
     Mesh Type = Full Rect (tiling needs Full Rect). Note the Pixels Per
     Unit you import at; Unity suggests 100.
  2. Put each layer on its own SpriteRenderer, far layers behind near
     ones. Set Draw Mode = Tiled and make Width three times the sprite
     width shown there.
  3. Add unity/FarviewLayer.cs to each. Copy scroll, autoscroll and width
     from frozen_dusk_8.json, and set Pixels Per Unit on the script to
     the same number you imported at. If the two differ the layer jumps.
  FarviewLayer.cs is the same file in every Farview export. Keep one copy
  in your project: two copies will not compile.

Any other engine
  Draw each layer at x = -(camera_x * scroll + time * autoscroll), wrapped
  to the layer width, and draw it twice so the wrap is covered.

Animated layers
  A file ending in _anim.png is a sprite sheet: 6 frames stacked top to
  bottom, each as tall as the layer (180 pixels), meant to play at 6 frames
  a second. The plain PNG next to it is frame 1, for when you want it still.
  Godot: the scene already plays them (godot/farview_anim.gd).
  Unity: set Sprite Mode = Multiple, slice with Grid By Cell Size, and
  animate the slices yourself; FarviewLayer.cs only scrolls.
  Elsewhere: draw the source rectangle starting at y = frame * 180.

preview.html plays the backdrop in a browser.

To reopen this exact backdrop, drop frozen_dusk_8.json onto the Farview window,
or paste this scene code into Farview:
FV1-eyJiaW9tZSI6ImZyb3plbiIsIm1vb2QiOiJkdXNrIiwic2VlZCI6OH0
