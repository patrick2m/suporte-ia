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
	"unicode/utf8"

	"github.com/jackc/pgx/v5/pgxpool"
	"github.com/joho/godotenv"
)

type server struct {
	pool           *pgxpool.Pool
	searchService  *searchService
	supportService *supportService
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
	search := &searchService{pool: pool, embeddings: ollama}
	s := &server{
		pool:           pool,
		searchService:  search,
		supportService: &supportService{searcher: search, chat: ollama},
	}

	mux := http.NewServeMux()
	mux.HandleFunc("GET /health", s.health)
	mux.HandleFunc("GET /search", s.search)
	mux.HandleFunc("POST /chat", s.chat)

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

type chatRequest struct {
	Question string `json:"question"`
}

func (c *chatRequest) validate() string {
	c.Question = strings.TrimSpace(c.Question)
	if c.Question == "" {
		return "informe a pergunta"
	}
	if utf8.RuneCountInString(c.Question) > 500 {
		return "a pergunta deve ter até 500 caracteres"
	}
	return ""
}

func (s *server) chat(w http.ResponseWriter, r *http.Request) {
	var body chatRequest
	if err := readJSON(w, r, &body); err != nil {
		writeDetail(w, http.StatusBadRequest, "requisição inválida")
		return
	}
	if detail := body.validate(); detail != "" {
		writeDetail(w, http.StatusBadRequest, detail)
		return
	}

	reply, err := s.supportService.answer(r.Context(), body.Question)
	if err != nil {
		writeError(w, err)
		return
	}
	writeJSON(w, http.StatusOK, reply)
}

func readJSON(w http.ResponseWriter, r *http.Request, body any) error {
	return json.NewDecoder(http.MaxBytesReader(w, r.Body, 100_000)).Decode(body)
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
