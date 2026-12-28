# usage: Tools/Cars/make.sh VIPER,JACKAL [look]   or   make.sh all
cd "$(dirname "$0")"; mkdir -p out; "/c/Program Files (x86)/Steam/steamapps/common/Blender/blender.exe" -b -t 5 --factory-startup --python make.py -- "$@" 2>&1 | grep -E "MADE|Error|Traceback|File .*(cars|kit|scenery|make)"
