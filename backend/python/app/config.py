from pydantic_settings import BaseSettings, SettingsConfigDict

class Settings(BaseSettings):
  model_config = SettingsConfigDict(env_file=".env")

  database_url: str
  ollama_base_url: str = "http://127.0.0.1:11434"
  embedding_model: str = "nomic-embed-text"
  chat_model: str = "gemma4:e4b"
  frontend_origin: str = "http://localhost:5173"

settings = Settings()