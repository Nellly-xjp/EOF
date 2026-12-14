space_void-blue_3 - made with Farview 1.7.3

Layers, far to near (draw them in this order):
  layers/00_void.png                640x360    scroll 0.02  
  layers/01_stars-far.png           640x360    scroll 0.06  
  layers/02_nebula.png              640x360    scroll 0.12  
  layers/03_stars.png               640x360    scroll 0.2   
  layers/04_nebula-near.png         640x360    scroll 0.3   
  layers/05_planets.png             640x360    scroll 0.5   
  layers/06_dust.png                640x360    scroll 1     

View size: 320x180 pixels. This backdrop is seen from above: every layer
is one tile that repeats seamlessly in all four directions, and scrolls on both axes.

scroll is how fast a layer moves compared with the camera: 0 stays fixed to
the screen, 1 moves with the world. autoscroll is a steady drift in pixels
per second (clouds, snow, embers).

Godot 4.3 or later
  Copy this whole folder to res://backdrops/space_void-blue_3/ and open
  godot/space_void-blue_3.tscn. It is a Node2D with one Parallax2D per layer.
  Instance it in your level. If you put the folder elsewhere, fix the
  texture paths at the top of the .tscn file.
  If your game window is more than twice as wide or as tall as a layer you
  will see the layer end: raise repeat_times on each Parallax2D, or export
  a larger tile from Farview.
  Layers follow the camera on both axes (scroll_scale is the same for x
  and y) and repeat on both (repeat_size has a width and a height).

Unity
  1. Import the PNGs with Filter Mode = Point, Compression = None and
     Mesh Type = Full Rect (tiling needs Full Rect). Note the Pixels Per
     Unit you import at; Unity suggests 100.
  2. Put each layer on its own SpriteRenderer, far layers behind near
     ones. Set Draw Mode = Tiled and make Width and Height each three
     times the size shown there.
  3. Add unity/FarviewLayer.cs to each and tick Repeat Vertically. Copy
     scroll, autoscroll, autoscrollY, width and height from
     space_void-blue_3.json, and set Pixels Per Unit on the script to the
     same number you imported at. If the two differ the layer jumps.
  FarviewLayer.cs is the same file in every Farview export. Keep one copy
  in your project: two copies will not compile.

Any other engine
  Draw each layer at x = -(camera_x * scroll + time * autoscroll) and
  y = -(camera_y * scroll + time * autoscrollY), each wrapped to the layer
  size, and draw it as a 2 by 2 block so the wrap is covered.

Animated layers
  A file ending in _anim.png is a sprite sheet: 6 frames stacked top to
  bottom, each as tall as the layer (360 pixels), meant to play at 6 frames
  a second. The plain PNG next to it is frame 1, for when you want it still.
  Godot: the scene already plays them (godot/farview_anim.gd).
  Unity: set Sprite Mode = Multiple, slice with Grid By Cell Size, and
  animate the slices yourself; FarviewLayer.cs only scrolls.
  Elsewhere: draw the source rectangle starting at y = frame * 360.

preview.html plays the backdrop in a browser.

To reopen this exact backdrop, drop space_void-blue_3.json onto the Farview window,
or paste this scene code into Farview:
FV1-eyJiaW9tZSI6InNwYWNlIiwibW9vZCI6InZvaWQtYmx1ZSIsInNlZWQiOjN9
