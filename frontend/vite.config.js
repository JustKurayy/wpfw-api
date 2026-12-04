import { readFileSync } from 'node:fs'
import { Agent } from 'node:https'
import { homedir } from 'node:os'
import { join } from 'node:path'
import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig(({ command }) => {
  if (command === 'build') return { plugins: [react()] }

  const certificateDirectory = join(homedir(), '.aspnet', 'https')
  const cert = readFileSync(join(certificateDirectory, 'wpfw-localhost.pem'))
  const key = readFileSync(join(certificateDirectory, 'wpfw-localhost.key'))

  return {
    plugins: [react()],
    server: {
      host: 'localhost',
      port: 5173,
      strictPort: true,
      https: { cert, key },
      proxy: {
        '/api': {
          target: 'https://localhost:7043',
          agent: new Agent({ ca: cert }),
        },
      },
    },
  }
})
