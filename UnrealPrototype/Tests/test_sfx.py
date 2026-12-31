import array
import math
import sys
import tempfile
import wave
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "Tools"))
from ember_sfx import CUES, RATE, write_wave

with tempfile.TemporaryDirectory() as folder:
    for name, (duration, *_) in CUES.items():
        with wave.open(write_wave(folder, name)) as sound:
            assert (sound.getnchannels(), sound.getsampwidth(), sound.getframerate()) == (1, 2, RATE)
            data = array.array("h", sound.readframes(sound.getnframes()))
            if sys.byteorder == 'big':
                data.byteswap()
            assert len(data) == round(duration * RATE)
            assert data[0] == data[-1] == 0
            rms = math.sqrt(sum(x*x for x in data) / len(data)) / 32768
            assert .015 < rms < .45 and max(map(abs, data)) < 30000, (name, rms)
            print(name, "RMS dBFS", round(20*math.log10(rms), 1))
