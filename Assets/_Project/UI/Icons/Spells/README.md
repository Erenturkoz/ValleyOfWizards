# Buyucu Arena spell icons

Generated with the built-in image_gen tool, one call per icon. Dark backgrounds are intentional. FireBolt.png was generated first; all other calls supplied FireBolt.png as the sole visual style reference. Original generated resolution is retained.

## Exact shared prompt

Every call used this text, followed by a blank line and `Subject: ` plus the corresponding subject below. All calls used `transparent_background: false`.

```text
Use case: stylized-concept
Asset type: single square game spell icon for the Unity wizard arena game Buyucu Arena; target 256x256, larger square output acceptable.
Style/medium: chunky stylised low-poly fantasy, like the KayKit character look, simple faceted geometry, flat shading, bold readable central silhouette that reads clearly at 48 pixels.
Scene/backdrop: uniform near-black violet background (#100d1c). A subtle dark violet stone rune-circle frame, centered, circular, front-facing, with chunky beveled stone segments and a few abstract geometric notch marks, no actual writing. The frame occupies 86 percent of the square width. Keep this exact frame design and scale consistent throughout the set.
Composition/framing: one centered isolated spell symbol filling about 65 percent of the square; generous safe margin; no cropping; strong separation between the bright element and subdued frame.
Lighting/mood: clean game UI asset, restrained elemental glow, crisp silhouette, broad flat color planes, minimal tiny particles.
Color palette: fire orange-red, frost cyan/ice blue, lightning yellow, wind mint green, water blue; dark violet frame remains secondary.
Constraints: one icon only, square image, no text, no letters, no numbers, no logos, no watermark, no UI labels, no multi-panel layout, no realistic textures, no elaborate scenery.
```

## Exact subjects

### FireBolt.png

```text
Subject: A single orange-red fire bolt projectile with a chunky bright flame head flying diagonally upward and a short tapered fiery tail.
```

### Blast.png

```text
Subject: A fiery orange-red explosion ring, broad circular shockwave with chunky outward flame spikes and an open dark center.
```

### IceLance.png

```text
Subject: One long sharp cyan ice spear pointing diagonally upward, broad faceted ice crystal lance with a bright icy edge.
```

### Shatter.png

```text
Subject: A burst of chunky cyan ice shards exploding radially outward from a fractured ice core, clearly separated angular pieces.
```

### RainCloud.png

```text
Subject: A chunky dark blue rain cloud with several large bright blue water drops falling beneath it. Water magic, no lightning.
```

### Lightning.png

```text
Subject: One bold yellow zigzag lightning strike descending vertically from above, with a small angular impact flash at the bottom.
```

### WindBlast.png

```text
Subject: A mint green gust of wind forming a broad sideways swirl, three thick tapering curved ribbons conveying a horizontal blast.
```

### Meteor.png

```text
Subject: A large faceted dark rock meteor falling diagonally downward, wrapped in orange-red fire, with a broad long flaming tail behind it.
```

### GlacialAge.png

```text
Subject: A huge cyan faceted glacier crowned by one large bold six-armed ice-blue snowflake, an imposing ice-age freezing spell.
```

### Cyclone.png

```text
Subject: A large swirling storm cyclone of blue-gray cloud bands with prominent yellow lightning bolts embedded around it; broad powerful spiral.
```

### Spark.png

```text
Subject: Exactly three small orange-red fire sparks flying outward in a clear fan formation, each with a chunky bright head and short flame tail.
```

### LavaPool.png

```text
Subject: A bubbling orange-red lava pool on the ground seen from an elevated angle, broad glowing oval surface, a few large lava bubbles, chunky dark rock rim.
```

### Blizzard.png

```text
Subject: A cyan and ice-blue snowstorm with thick swirling snow ribbons around three bold snowflakes, dynamic circular cold wind.
```

### IceShards.png

```text
Subject: Several long narrow cyan ice needles fanning outward from a shared origin at the bottom, sharp faceted spikes in a clearly readable fan.
```

### Tornado.png

```text
Subject: A mint green tornado tapering downward, three broad faceted spiral bands pulling small mint fragments inward toward its narrow base.
```

### StaticRain.png

```text
Subject: A chunky dark violet storm cloud with several yellow electric rain streaks falling beneath it, short zigzag electric droplets in parallel columns.
```

## Exact reference instruction

For every icon except FireBolt, this text was appended immediately after its subject, on a new line. FireBolt.png was passed through `referenced_image_paths`.

```text
Input image: FireBolt.png is a STYLE REFERENCE ONLY. Match its chunky flat-shaded polygon rendering, dark background, and the same violet circular stone frame exactly. Replace the fire projectile entirely with the requested Subject; keep the reference frame and framing.
```

For future icons, reuse the shared prompt, supply FireBolt.png as the style reference, replace the Subject line, and append the reference instruction. Keep the element colors and simple silhouettes consistent.


## Water and earth additions

Generated with the built-in image_gen tool, one call per icon, using FireBolt.png and RainCloud.png as style references. The exact shared prompt and reference instruction above were reused, changing only the Color palette and Subject lines below. Outputs were downscaled to 256x256 RGBA PNG; dark backgrounds remain opaque.

### WaterBead.png

```text
Subject: A single round teal water droplet orb flying diagonally with a short splash tail.
Color palette: water teal #2BC6A5, deep #126D69, foam #BEFFE4, distinct from frost cyan and the old water blue of RainCloud; dark violet frame remains secondary.
```

### Undertow.png

```text
Subject: A swirling inward teal whirlpool spiral pulling toward its centre.
Color palette: water teal #2BC6A5, deep #126D69, foam #BEFFE4, distinct from frost cyan and the old water blue of RainCloud; dark violet frame remains secondary.
```

### Shallows.png

```text
Subject: A flat oval puddle with gentle concentric ripples.
Color palette: water teal #2BC6A5, deep #126D69, foam #BEFFE4, distinct from frost cyan and the old water blue of RainCloud; dark violet frame remains secondary.
```

### FoamRing.png

```text
Subject: A flat ring of white-teal foam bursting outward.
Color palette: water teal #2BC6A5, deep #126D69, foam #BEFFE4, distinct from frost cyan and the old water blue of RainCloud; dark violet frame remains secondary.
```

### Tide.png

```text
Subject: A huge curling teal wave crest, the ultimate.
Color palette: water teal #2BC6A5, deep #126D69, foam #BEFFE4, distinct from frost cyan and the old water blue of RainCloud; dark violet frame remains secondary.
```

### Pebble.png

```text
Subject: A small faceted clay stone flying fast with motion streaks.
Color palette: earth clay #C08E55, dark soil #67513E, cracked surface #F1D6A2; chunky opaque low-poly rock silhouettes; dark violet frame remains secondary.
```

### RockHammer.png

```text
Subject: A heavy chunky boulder-headed stone hammer striking.
Color palette: earth clay #C08E55, dark soil #67513E, cracked surface #F1D6A2; chunky opaque low-poly rock silhouettes; dark violet frame remains secondary.
```

### FaultStrike.png

```text
Subject: A circular ground crack splitting open with a glow in the seams.
Color palette: earth clay #C08E55, dark soil #67513E, cracked surface #F1D6A2; chunky opaque low-poly rock silhouettes; dark violet frame remains secondary.
```

### RubbleVolley.png

```text
Subject: Three chunky rocks flying in a narrow fan.
Color palette: earth clay #C08E55, dark soil #67513E, cracked surface #F1D6A2; chunky opaque low-poly rock silhouettes; dark violet frame remains secondary.
```

### Collapse.png

```text
Subject: A small sinkhole with stones falling inward.
Color palette: earth clay #C08E55, dark soil #67513E, cracked surface #F1D6A2; chunky opaque low-poly rock silhouettes; dark violet frame remains secondary.
```

### Quake.png

```text
Subject: A wide shockwave ring of upheaved rock slabs, the ultimate.
Color palette: earth clay #C08E55, dark soil #67513E, cracked surface #F1D6A2; chunky opaque low-poly rock silhouettes; dark violet frame remains secondary.
```
