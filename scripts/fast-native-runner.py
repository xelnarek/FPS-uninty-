#!/usr/bin/env python3
"""Convert the isolated Ember workflow to overlap Windows smoke with Android build.

Does not dispatch or publish anything. Input must be an unmodified exact runner
workflow with a two-entry native matrix. All guards, version checks and artifact
names are retained. The next authorized build can use the generated workflow.
"""
from pathlib import Path
import sys

CACHE = '''      - name: Restore/save Unity Library (platform isolated)
        uses: actions/cache@0057852bfaa89a56745cba8c7296529d2fc39830 # v4.3.0
        continue-on-error: true
        env:
          SEGMENT_DOWNLOAD_TIMEOUT_MINS: 2
        with:
          path: Library
          key: EmberFPS-${{ runner.os }}-6000.6.12f1-${{ matrix.target }}-${{ hashFiles('Assets/**', 'Packages/**', 'ProjectSettings/**') }}
          restore-keys: |
            EmberFPS-${{ runner.os }}-6000.6.12f1-${{ matrix.target }}-
'''


def transform(source: str) -> str:
    begin = source.index('  native:\n')
    smoke = source.index('\n  smoke:\n', begin)
    job = source[begin:smoke]
    windows = job.index('          - label: Windows\n')
    android = job.index('          - label: Android\n')
    steps = job.index('    steps:\n')
    assert windows < android < steps
    prefix, win, mobile, shared = job[:windows], job[windows:android], job[android:steps], job[steps:]
    build = '      - name: Build native Unity player\n'
    assert shared.count(build) == 1
    shared = shared.replace(build, CACHE + build)
    jobs = prefix.replace('  native:', '  native_windows:', 1) + win + shared + '\n' + prefix.replace('  native:', '  native_android:', 1) + mobile + shared
    tail = source[smoke:].replace('    needs: native\n    if: always() && !cancelled()', '    needs: native_windows\n    if: ${{ needs.native_windows.result == \'success\' }}', 1)
    assert 'needs: native_windows' in tail and 'Build native Unity player' in jobs
    return source[:begin] + jobs + tail


if __name__ == '__main__':
    if len(sys.argv) != 3:
        raise SystemExit('usage: fast-native-runner.py original.yml optimized.yml')
    Path(sys.argv[2]).write_text(transform(Path(sys.argv[1]).read_text()))
