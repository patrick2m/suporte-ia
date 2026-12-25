package main

import (
	"io"
	"net/http"
	"net/http/httptest"
	"strings"
	"testing"
)

func newTestServer(t *testing.T, ollama http.HandlerFunc) *server {
	fake := httptest.NewServer(ollama)
	t.Cleanup(fake.Close)

	chat := newOllamaService(config{ollamaBaseURL: fake.URL})
	return &server{supportService: &supportService{searcher: &fakeSearch{}, chat: chat}}
}

func post(handler http.HandlerFunc, body string) *httptest.ResponseRecorder {
	recorder := httptest.NewRecorder()
	handler(recorder, httptest.NewRequest(http.MethodPost, "/", strings.NewReader(body)))
	return recorder
}

func TestChatStream(t *testing.T) {
	var sent string
	s := newTestServer(t, func(w http.ResponseWriter, r *http.Request) {
		body, _ := io.ReadAll(r.Body)
		sent = string(body)
		io.WriteString(w, `{"message": {"content": "{\"trechos\": [1], \"resposta\": \"Olá"}}`+"\n")
		io.WriteString(w, `{"message": {"content": " 😀\"}"}}`+"\n")
	})

	got := post(s.chatStream, `{"question": "oi"}`).Body.String()
	want := `data: {"text":"Olá"}` + "\n\n" +
		`data: {"text":" 😀"}` + "\n\n" +
		`data: {"sources":[{"source":"planos.md","section":"Time"}]}` + "\n\n"
	if got != want {
		t.Errorf("recebi:\n%s\nesperava:\n%s", got, want)
	}

	for _, part := range []string{`"temperature":0`, `"num_predict":500`, `"properties":{"trechos"`} {
		if !strings.Contains(sent, part) {
			t.Errorf("faltou %s no pedido ao Ollama: %s", part, sent)
		}
	}
}

func TestChatErrors(t *testing.T) {
	s := newTestServer(t, func(w http.ResponseWriter, r *http.Request) {
		w.WriteHeader(http.StatusInternalServerError)
	})

	cases := []struct {
		name string
		body string
		want int
	}{
		{"JSON quebrado", `{"question":`, http.StatusBadRequest},
		{"pergunta em branco", `{"question": " "}`, http.StatusBadRequest},
		{"pergunta com 501", `{"question": "` + strings.Repeat("a", 501) + `"}`, http.StatusBadRequest},
		{"500 acentos, mas IA fora do ar", `{"question": "` + strings.Repeat("ã", 500) + `"}`, http.StatusServiceUnavailable},
	}

	for _, c := range cases {
		t.Run(c.name, func(t *testing.T) {
			for route, handler := range map[string]http.HandlerFunc{"/chat": s.chat, "/chat/stream": s.chatStream} {
				if got := post(handler, c.body).Code; got != c.want {
					t.Errorf("%s deu %d, esperava %d", route, got, c.want)
				}
			}
		})
	}
}
