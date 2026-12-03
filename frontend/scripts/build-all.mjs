import{spawnSync}from'node:child_process';const r=spawnSync('pnpm',['-r','--if-present','build'],{stdio:'inherit',shell:process.platform==='win32'});process.exit(r.status??1);
