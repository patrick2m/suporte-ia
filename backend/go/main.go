package main

import (
	"cmp"
	"context"
	"encoding/json"
	"errors"
	"log"
	"net/http"
	"strconv"
	"strings"

	"github.com/jackc/pgx/v5/pgxpool"
	"github.com/joho/godotenv"
)

type server struct {
	pool          *pgxpool.Pool
	searchService *searchService
}

func main() {
	if err := run(); err != nil {
		log.Fatal(err)
	}
}

func run() error {
	_ = godotenv.Load()

	cfg, err := loadConfig()
	if err != nil {
		return err
	}

	pool, err := pgxpool.New(context.Background(), cfg.databaseURL)
	if err != nil {
		return err
	}
	defer pool.Close()

	ollama := newOllamaService(cfg)
	s := &server{
		pool:          pool,
		searchService: &searchService{pool: pool, embeddings: ollama},
	}

	mux := http.NewServeMux()
	mux.HandleFunc("GET /health", s.health)
	mux.HandleFunc("GET /search", s.search)

	log.Printf("API em http://localhost:%s", cfg.port)
	return http.ListenAndServe(":"+cfg.port, mux)
}

func (s *server) health(w http.ResponseWriter, r *http.Request) {
	if err := s.pool.Ping(r.Context()); err != nil {
		writeError(w, err)
		return
	}
	writeJSON(w, http.StatusOK, map[string]string{"status": "ok"})
}

func (s *server) search(w http.ResponseWriter, r *http.Request) {
	query := r.URL.Query()

	question := query.Get("q")
	if strings.TrimSpace(question) == "" {
		writeDetail(w, http.StatusBadRequest, "informe a pergunta em q")
		return
	}

	top, err := strconv.Atoi(cmp.Or(query.Get("top"), "4"))
	if err != nil {
		writeDetail(w, http.StatusBadRequest, "top deve ser um número inteiro")
		return
	}

	chunks, err := s.searchService.search(r.Context(), question, min(max(top, 1), 10))
	if err != nil {
		writeError(w, err)
		return
	}
	writeJSON(w, http.StatusOK, chunks)
}

func writeError(w http.ResponseWriter, err error) {
	log.Print(err)
	if errors.Is(err, errAIUnavailable) {
		writeDetail(w, http.StatusServiceUnavailable, "serviço de IA indisponível")
		return
	}
	writeDetail(w, http.StatusInternalServerError, "erro interno")
}

func writeDetail(w http.ResponseWriter, status int, detail string) {
	writeJSON(w, status, map[string]string{"detail": detail})
}

func writeJSON(w http.ResponseWriter, status int, body any) {
	w.Header().Set("Content-Type", "application/json; charset=utf-8")
	w.WriteHeader(status)
	if err := json.NewEncoder(w).Encode(body); err != nil {
		log.Print(err)
	}
}
