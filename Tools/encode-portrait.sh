#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
raw=${1:-Recordings/FirstLight.rgb}
wav='Assets/Flora/Audio/Flora - First Light.wav'
out=Recordings/FLORA-First-Light.mp4
mkdir -p Recordings
if [ "$(wc -c < "$raw")" -ne $((1080*1920*3*984)) ]; then
    echo "Expected 24 lead-in and 960 programme frames" >&2
    exit 1
fi
# The lead-in covers the same audio samples as the last 24 frames.
# Fade to its final frame at t=959/60 without repeating frame zero.
ffmpeg -hide_banner -n -f rawvideo -pixel_format rgb24 -video_size 1080x1920 -framerate 60 -i "$raw" \
    -i "$wav" -filter_complex \
    '[0:v]vflip,scale=out_color_matrix=bt709,format=yuv444p,split[full][lead];
     [lead]trim=end_frame=24,setpts=PTS-STARTPTS[tail];
     [full]trim=start_frame=24,setpts=PTS-STARTPTS[main];
     [main][tail]xfade=transition=fade:duration=0.383333:offset=15.6,format=yuv420p[video]' \
    -map '[video]' -map 1:a -c:v libx264 -preset fast -crf 16 \
    -colorspace bt709 -color_primaries bt709 -color_trc bt709 \
    -c:a aac -b:a 192k -movflags +faststart -t 16 "$out"
