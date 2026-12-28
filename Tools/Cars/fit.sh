# rebuilds all cars, reads them into Unity and measures the room above each tire
cd "$(dirname "$0")/../.."; printf 'VIPER,JACKAL,BULWARK,OXIDE\nSPECTER,MASTODON,SKIPJACK,RONIN\nDOZER,FURNACE,KINGPIN\nKIT0,KIT1,KIT2,KIT3,KIT4\n' | xargs -P 4 -I{} bash Tools/Cars/make.sh {} | grep -v "^MADE"
rm -f rooms.txt; U="call SlagBowl.EditorTools."; timeout 110 bash Tools/Cars/unity.sh refresh "${U}CarLook.Reload x" "${U}TireFit.Rooms rooms.txt" | grep "EXC\|rror"; for i in $(seq 1 60); do [ -f rooms.txt ] && break; sleep 1; done; cat rooms.txt
