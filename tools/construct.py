"""Build one or all ports from blueprints.json, including shadows and damage data."""
import argparse
import os
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory
import time

import tide
from blueprints import PORTS

def run(*cmd):
    subprocess.run(cmd, cwd=tide.ROOT, check=True)

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("port", nargs="?", choices=(*PORTS,"Capital","all"), default="all")
    args=parser.parse_args()
    capital=args.port=="Capital"
    ids=list(range(3)) if args.port=="all" else [1 if capital else PORTS.index(args.port)]
    if capital:
        from capital import extend
        extend(tide.catalog)
        tide.capital=True
    path=tide.ROOT/"tools"/"docklight"
    run("dotnet","build",path/"DockLight.csproj","-c","Release","--nologo","-m:1","-v:q")
    # Stage all requested files. A rejected recipe or failed lighting pass
    # leaves the previous playable set in place.
    with TemporaryDirectory(dir=tide.cache) as temp:
        folder=Path(temp)
        for i in ids:
            start=time.monotonic()
            tide.build_tide(i,folder)
            run("dotnet",path/"bin"/"Release"/"net8.0"/"DockLight.dll",str(i),folder)
            if not (folder/f"{i}.dat").stat().st_size:
                raise ValueError("Baker did not make a city")
            print(f"{PORTS[i]}  {len(tide.blueprints)} buildings  {time.monotonic()-start:.1f} s")
        for item in folder.glob("*.dat"):
            name=item.name.replace("1.dat","capital.dat") if capital else item.name
            os.replace(item,tide.ROOT/"assets"/"tide"/name)

if __name__=="__main__":
    main()
