extends Sprite2D
## Plays a Farview animated layer: a sprite sheet with its frames stacked top to bottom.

@export var fps: float = 6.0
var _t := 0.0

func _process(delta: float) -> void:
	_t += delta
	frame = int(_t * fps) % (hframes * vframes)
