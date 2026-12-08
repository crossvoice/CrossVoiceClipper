"""Runs pip as if it were on Linux x86-64 with CPython 3.13 (L1, D140).

pip's --platform, --python-version, --implementation and --abi choose the wheels for another platform, but pip still evaluates
the requirements' environment markers for the platform it runs on. torch's Linux wheel needs its CUDA libraries as
«nvidia-*» wheels and triton only under «platform_system == "Linux"», so a Linux lock resolved on Windows would leave them
out (and add Windows-only packages such as colorama). This wrapper gives pip the marker environment of Clipper's Linux
target first, then runs it with the arguments it got:

    python tools/models/pip_linux.py install --dry-run --report report.json --platform manylinux_2_28_x86_64 ... -r requirements.in

build_catalog.py runs it for the Linux packages; it is not used at run time.
"""

import sys

from pip._vendor.packaging import markers

LINUX = {
    "implementation_name": "cpython",
    "implementation_version": "3.13.18",
    "os_name": "posix",
    "platform_machine": "x86_64",
    "platform_python_implementation": "CPython",
    "platform_release": "",
    "platform_system": "Linux",
    "platform_version": "",
    "python_full_version": "3.13.18",
    "python_version": "3.13",
    "sys_platform": "linux",
}


def linux_environment():
    return dict(LINUX)


markers.default_environment = linux_environment

from pip._internal.cli.main import main  # noqa: E402  (after the patch, on purpose)

if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
