#!/usr/bin/env python3
"""
Tier 1 Offline Guide Drone Voice Generator for SE-Lab 69/13.8 kV.
Uses Microsoft Edge Neural TTS (edge-tts) to synthesize all lines in
drone_voice_manifest.json into Assets/Resources/Audio/DroneVoice/.

If ffmpeg is available on PATH, applies a subtle compact-drone-speaker EQ
and exports mono .ogg (libvorbis). Otherwise falls back cleanly to .mp3.
"""

import argparse
import asyncio
import json
import os
import shutil
import subprocess
import sys
from pathlib import Path

try:
    import edge_tts
except ImportError:
    print(
        "[DroneVoice] Missing 'edge-tts'. Install with:\n"
        "  pip install -r Tools/DroneVoice/requirements.txt",
        file=sys.stderr,
    )
    sys.exit(1)

DEFAULT_VOICE = "en-US-AndrewNeural"
DRONE_EQ_FILTER = "highpass=f=240,lowpass=f=5800,equalizer=f=2600:t=q:w=1.2:g=3,dynaudnorm"


async def synthesize_mp3(text: str, voice: str, dest_mp3: Path) -> None:
    communicate = edge_tts.Communicate(text=text, voice=voice)
    await communicate.save(str(dest_mp3))


def convert_to_drone_ogg(src_mp3: Path, dest_ogg: Path) -> bool:
    cmd = [
        "ffmpeg",
        "-y",
        "-loglevel",
        "error",
        "-i",
        str(src_mp3),
        "-ac",
        "1",
        "-af",
        DRONE_EQ_FILTER,
        "-c:a",
        "libvorbis",
        "-q:a",
        "4",
        str(dest_ogg),
    ]
    result = subprocess.run(cmd, check=False)
    return result.returncode == 0


async def generate_all(manifest_path: Path, out_dir: Path, voice: str, force: bool) -> int:
    if not manifest_path.is_file():
        print(f"[DroneVoice] Manifest not found: {manifest_path}", file=sys.stderr)
        return 1

    with manifest_path.open("r", encoding="utf-8") as f:
        manifest = json.load(f)

    out_dir.mkdir(parents=True, exist_ok=True)
    has_ffmpeg = shutil.which("ffmpeg") is not None
    if has_ffmpeg:
        print(f"[DroneVoice] ffmpeg detected -> exporting EQ-processed mono .ogg ({voice})")
    else:
        print(f"[DroneVoice] ffmpeg not found -> exporting .mp3 directly ({voice})")

    generated = 0
    skipped = 0

    for clip_id, line_text in manifest.items():
        ogg_path = out_dir / f"{clip_id}.ogg"
        mp3_path = out_dir / f"{clip_id}.mp3"

        if not force and (ogg_path.exists() or mp3_path.exists()):
            skipped += 1
            continue

        tmp_mp3 = out_dir / f"__tmp_{clip_id}.mp3"
        try:
            await synthesize_mp3(line_text, voice, tmp_mp3)
            if has_ffmpeg:
                if convert_to_drone_ogg(tmp_mp3, ogg_path):
                    tmp_mp3.unlink(missing_ok=True)
                    if mp3_path.exists():
                        mp3_path.unlink(missing_ok=True)
                else:
                    shutil.move(str(tmp_mp3), str(mp3_path))
            else:
                shutil.move(str(tmp_mp3), str(mp3_path))
                if ogg_path.exists():
                    ogg_path.unlink(missing_ok=True)

            generated += 1
            print(f"  + {clip_id}")
        except Exception as exc:
            if tmp_mp3.exists():
                tmp_mp3.unlink(missing_ok=True)
            print(f"  ! Failed {clip_id}: {exc}", file=sys.stderr)

    print(f"[DroneVoice] Done. Generated: {generated}, Skipped: {skipped}, Output: {out_dir}")
    return 0


def main() -> int:
    script_dir = Path(__file__).resolve().parent
    repo_root = script_dir.parent.parent
    default_manifest = script_dir / "drone_voice_manifest.json"
    default_out = repo_root / "Assets" / "Resources" / "Audio" / "DroneVoice"

    parser = argparse.ArgumentParser(description="Generate offline Guide Drone TTS clips for SE-Lab.")
    parser.add_argument("--voice", default=DEFAULT_VOICE, help=f"edge-tts voice name (default: {DEFAULT_VOICE})")
    parser.add_argument("--manifest", type=Path, default=default_manifest, help="Path to drone_voice_manifest.json")
    parser.add_argument("--out", type=Path, default=default_out, help="Output folder under Assets/Resources/")
    parser.add_argument("--force", action="store_true", help="Regenerate clips even if already present")
    args = parser.parse_args()

    return asyncio.run(generate_all(args.manifest, args.out, args.voice, args.force))


if __name__ == "__main__":
    raise SystemExit(main())
