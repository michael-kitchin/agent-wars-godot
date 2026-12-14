# Draws every flag of a list into one picture.
#
# Purpose: Godot reads the SVG files, so the picture matches what the client could draw itself.
# When to use: Run by build.py as `godot --headless --script render_flags.gd -- <list file> <output png> <columns>`.
# Expected outcome: Writes the picture and prints "OK <count>", or prints "FAIL <code>" for each flag that cannot be drawn
#                   or comes out blank and writes nothing.
# Exceptions: None.
extends SceneTree

const BOX_WIDTH := 60
const BOX_HEIGHT := 40
const DRAW_FACTOR := 4

var _reason := ""


func _init() -> void:
	var args := OS.get_cmdline_user_args()
	var rows := Array(FileAccess.get_file_as_string(args[0]).split("\n")).filter(func(line: String) -> bool: return not line.is_empty())
	var out_path: String = args[1]
	var columns := int(args[2])
	var failures := PackedStringArray()
	var atlas_rows := ceili(float(rows.size()) / columns)
	var atlas := Image.create(columns * BOX_WIDTH, atlas_rows * BOX_HEIGHT, false, Image.FORMAT_RGBA8)
	atlas.fill(Color(0, 0, 0, 0))
	for index in rows.size():
		var parts: PackedStringArray = rows[index].split("\t")
		var code := parts[0]
		var flag := _draw(parts[1])
		if flag == null:
			failures.append(code + " (" + _reason + ")")
			continue
		var x := (index % columns) * BOX_WIDTH + (BOX_WIDTH - flag.get_width()) / 2
		var y := (index / columns) * BOX_HEIGHT + (BOX_HEIGHT - flag.get_height()) / 2
		atlas.blit_rect(flag, Rect2i(0, 0, flag.get_width(), flag.get_height()), Vector2i(x, y))
	if failures.size() > 0:
		for code in failures:
			print("FAIL ", code)
		quit(1)
		return
	atlas.save_png(out_path)
	print("OK ", rows.size())
	quit(0)


# Draws one SVG file at four times the box and shrinks it to fit, or returns null when it is blank or fails.
func _draw(path: String) -> Image:
	var text := FileAccess.get_file_as_string(path)
	if text.is_empty():
		_reason = "empty file"
		return null
	var probe := Image.new()
	if probe.load_svg_from_string(text, 1.0) != OK or probe.get_width() == 0 or probe.get_height() == 0:
		_reason = "probe failed"
		return null
	var wide_fit := float(BOX_WIDTH * DRAW_FACTOR) / probe.get_width()
	var high_fit := float(BOX_HEIGHT * DRAW_FACTOR) / probe.get_height()
	var scale := minf(wide_fit, high_fit)
	var big := Image.new()
	if big.load_svg_from_string(text, scale) != OK:
		_reason = "draw failed"
		return null
	var width := maxi(1, mini(BOX_WIDTH, roundi(big.get_width() / float(DRAW_FACTOR))))
	var height := maxi(1, mini(BOX_HEIGHT, roundi(big.get_height() / float(DRAW_FACTOR))))
	big.resize(width, height, Image.INTERPOLATE_LANCZOS)
	big.convert(Image.FORMAT_RGBA8)
	var opaque := 0
	for y in height:
		for x in width:
			if big.get_pixel(x, y).a > 0.05:
				opaque += 1
	if opaque < width * height / 10:
		_reason = "blank: %d of %d" % [opaque, width * height]
		return null
	return big
