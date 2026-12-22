import express from 'express'
import pg from 'pg'
import { config } from './config.ts'

const pool = new pg.Pool({ connectionString: config.databaseUrl })
pool.on('error', (error) => console.error('Conexão com o banco caiu:', error.message))

const app = express()

app.get('/health', async (_req, res) => {
  await pool.query('SELECT 1')
  res.json({ status: 'ok' })
})

app.listen(config.port, () => {
  console.log(`API em http://localhost:${config.port}`)
})