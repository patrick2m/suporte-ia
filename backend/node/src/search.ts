import type pg from 'pg'
import type { EmbeddingService } from './ai.ts'

export type Chunk = {
  source: string
  section: string
  content: string
  distance: number
}

const SEARCH_SQL = `
  SELECT "Source" AS source, "Section" AS section, "Content" AS content,
  "Embedding" <=> $1::vector AS distance
  FROM "Chunks"
  WHERE "Embedding" IS NOT NULL
  ORDER BY distance
  LIMIT $2
`

export class SearchService {
  private readonly pool: pg.Pool
  private readonly embeddings: EmbeddingService

  constructor(pool: pg.Pool, embeddings: EmbeddingService) {
    this.pool = pool
    this.embeddings = embeddings
  }

  async search(question: string, top: number): Promise<Chunk[]> {
    const vector = await this.embeddings.embedQuery(question)
    const result = await this.pool.query<Chunk>(SEARCH_SQL, [JSON.stringify(vector), top])
    return result.rows
  }
}