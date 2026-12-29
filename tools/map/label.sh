#!/bin/bash
# Writes the names on a map:  tools/map/label.sh map.png [out.png] [segments]
f="${1:-build/county/map.png}"; o="${2:-${f%.png}-names.png}"; a=(); while read -r x y n; do [[ $n == \#* && -z $3 ]] && continue; a+=(-annotate "+$((x+6))+$((y+4))" "$n"); done < "$f.txt"
magick "$f" -font DejaVu-Sans -pointsize 11 -fill black -stroke none "${a[@]}" "$o"
