# press/loop.mp4: the best eight seconds. <clip> <from> <seconds>, straight cuts, last one back into the first
P=(t-lane 0.4 2.1  t-slide 3.2 2.0  t-blower 0.6 1.7  verb-3 1.2 2.4); IN=(); FL=""; i=0
while [ $((i * 3)) -lt ${#P[@]} ]; do IN+=(-ss "${P[$((i*3+1))]}" -t "${P[$((i*3+2))]}" -i "$C/${P[$((i*3))]}.mp4"); FL+="[$i:v]fps=30,scale=1280:720:flags=lanczos,setsar=1,setpts=PTS-STARTPTS[v$i];"; i=$((i+1)); done
for ((k=0;k<i;k++)); do FL+="[v$k]"; done; $FF "${IN[@]}" -filter_complex "${FL}concat=n=$i:v=1,format=yuv420p[v]" -map "[v]" -an -c:v libx264 -preset veryfast -crf 10 "$F/loop.mid.mp4" && encode "$F/loop.mid.mp4" "format=yuv420p" press/loop.mp4 21 38; rm -f "$F/loop.mid.mp4"
