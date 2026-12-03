import subprocess, time, datetime

with open("vram.log", "w") as f:
    f.write("timestamp,used_mb\n")
    while True:
        try:
            mb = subprocess.check_output(
                ["nvidia-smi","--query-gpu=memory.used","--format=csv,noheader,nounits"],
                text=True).strip().split("\n")[0].strip()
            line = f"{datetime.datetime.now().isoformat(timespec='seconds')},{mb}"
            f.write(line + "\n")
            f.flush()
        except Exception as e:
            f.write(f"err,{e}\n"); f.flush()
        time.sleep(30)
