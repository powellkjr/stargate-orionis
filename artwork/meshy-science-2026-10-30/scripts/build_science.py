from pathlib import Path
import bpy
p=Path(__file__).resolve().parent
for filename in ['prepare_science.py','optimize_science.py','export_science.py','preserve_extra.py','cleanup_science.py']:
    code=p/filename
    exec(compile(code.read_text(),str(code),'exec'),{'__file__':str(code)})
