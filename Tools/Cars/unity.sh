# usage: unity.sh "command" ["command" ...]   sends lines to the open editor through DevBridge and prints the answers. "refresh" waits for the compile.
cd "$(dirname "$0")/../.."; D=DevBridge
wait_idle(){ for i in $(seq 1 ${1:-600}); do s=$(cat $D/status.txt 2>/dev/null); case "$s" in *"compiling=False updating=False"*) [ ! -f $D/cmd.txt ] && return 0;; esac; sleep .2; done; echo "editor not answering: $s"; return 1; }
for c in "$@"; do
  wait_idle || exit 1; n=$(wc -c < $D/log.txt); echo "$c" > $D/cmd.tmp; mv $D/cmd.tmp $D/cmd.txt; sleep .4; wait_idle || exit 1
  if [ "$c" = refresh ]; then sleep 1.5; wait_idle; grep -i "error" $D/compile.txt | head -20; fi
  tail -c +$((n+1)) $D/log.txt | grep -v "^$" | cut -c1-1800 | tail -${T:-12}
done
