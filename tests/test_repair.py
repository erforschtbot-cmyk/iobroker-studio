"""Run the embedded Bash logic with simulated commands only."""
import subprocess
import unittest
from pathlib import Path

SCRIPT = (Path(__file__).resolve().parents[1] / 'Programm/Programm/repair.txt').read_text()
FUNCTIONS = SCRIPT[SCRIPT.index('headline() {'):SCRIPT.index('headline "ioBroker Tool - universelle Reparatur"')]
END = SCRIPT[SCRIPT.index('if ! repair_steps; then'):SCRIPT.rindex('\nIOBROKER_TOOL_REPAIR')]
MOCK = '''
set -u
FAILURES=0; FAILED_DESCRIPTIONS=(); STEPS=0; LOG_FILE=mock; STOPPED=false
ROOT_MODE=none; IOB_DIR=$PWD; STUDIO_REPAIR_NODE=0; STUDIO_REPAIR_BASE=0
STUDIO_REPAIR_CONTROLLER=1; STUDIO_REPAIR_NATIVE=0; STUDIO_REPAIR_ADAPTERS=1
STUDIO_REPAIR_BOOTTARGET=0; STUDIO_REPAIR_OSUPDATES=0
have(){ return 1; }; show_diagnostics(){ :; }; boot_target_state(){ :; }
as_iobroker_user(){ exit 99; }; as_root(){ exit 98; }
sleep(){ SECONDS=$((SECONDS+2)); }
state=running; bad=none
run_iob(){
    if [ "$1" = status ]; then echo "ioBroker is $state on this host."; return; fi
    echo "CALL $*"
    [ "$bad" != "$*" ] || return 1
    case "$1" in
        stop) [ "$bad" = stuck ] || state='not running';;
        start) [ "$bad" = offline ] || state=running;;
    esac
    return 0
}
'''


class Repair(unittest.TestCase):
    def shell(self, code, rc=0):
        proc = subprocess.run(['bash'], input=FUNCTIONS + MOCK + code, text=True,
                              capture_output=True, timeout=8)
        self.assertEqual(proc.returncode, rc, proc.stderr + proc.stdout)
        return proc.stdout

    def test_local_status(self):
        for text, expected in [('ioBroker läuft nicht', 'stopped'),
                               ('ioBroker is not running on this host.\nAt least one ioBroker host is running.', 'stopped'),
                               ('No ioBroker host is running.', 'unknown'),
                               ('ioBroker is running on this host.', 'running')]:
            self.assertEqual(self.shell("run_iob(){ echo '" + text + "'; }; controller_state").strip(), expected)

    def test_failed_or_unconfirmed_stop(self):
        for bad in ['stop', 'stuck']:
            out = self.shell('bad=' + bad + '\n' + END, 10)
            self.assertNotIn('CALL upgrade', out)
            self.assertIn('CALL start', out)

    def test_repository_failure(self):
        out = self.shell('bad=update\n' + END, 10)
        self.assertNotIn('CALL upgrade -y', out)
        self.assertIn('CALL start', out)

    def test_controller_failure(self):
        out = self.shell("bad='upgrade self'\n" + END, 10)
        self.assertIn('CALL upgrade -y', out)
        self.assertIn('CALL start', out)
        self.assertNotIn('iobroker.js-controller@latest', SCRIPT)

    def test_start_timeout(self):
        self.shell('bad=offline\n' + END, 20)

    def test_delayed_start(self):
        self.shell('SECONDS=0; state="not running"; sleep(){ state=running; }; wait_for_state running 60')

    def test_success(self):
        self.assertIn('CALL start', self.shell(END))
        self.assertNotIn('autoremove', SCRIPT)
