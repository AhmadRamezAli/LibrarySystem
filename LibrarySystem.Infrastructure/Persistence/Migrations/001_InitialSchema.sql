BEGIN;

CREATE EXTENSION IF NOT EXISTS vector;

CREATE TABLE users (
    id uuid PRIMARY KEY,
    full_name text NOT NULL,
    email text NOT NULL CONSTRAINT users_email_key UNIQUE,
    password_hash text NOT NULL,
    role integer NOT NULL CHECK (role IN (0, 1)),
    created_at timestamptz NOT NULL
);

CREATE TABLE books (
    id uuid PRIMARY KEY,
    isbn text NOT NULL CONSTRAINT books_isbn_key UNIQUE,
    title text NOT NULL,
    author text NOT NULL,
    published_year integer,
    total_copies integer NOT NULL CHECK (total_copies > 0),
    available_copies integer NOT NULL,
    created_at timestamptz NOT NULL,
    CHECK (available_copies BETWEEN 0 AND total_copies)
);

CREATE TABLE borrowings (
    id uuid PRIMARY KEY,
    book_id uuid NOT NULL REFERENCES books(id),
    user_id uuid NOT NULL REFERENCES users(id),
    created_at timestamptz NOT NULL,
    due_at timestamptz NOT NULL,
    returned_at timestamptz,
    CHECK (due_at > created_at),
    CONSTRAINT borrowings_return_date_check
        CHECK (returned_at IS NULL OR returned_at >= created_at)
);

CREATE INDEX ix_borrowings_active_user
    ON borrowings(user_id) WHERE returned_at IS NULL;

CREATE INDEX ix_borrowings_book ON borrowings(book_id);
CREATE INDEX ix_borrowings_user ON borrowings(user_id);

CREATE TABLE book_documents (
    id uuid PRIMARY KEY,
    book_id uuid NOT NULL REFERENCES books(id) ON DELETE CASCADE,
    file_name text NOT NULL,
    file_path text NOT NULL,
    page_count integer NOT NULL CHECK (page_count >= 0),
    status integer NOT NULL CHECK (status IN (0, 1, 2)),
    error_message varchar(1000),
    embedding_model text,
    uploaded_at timestamptz NOT NULL,
    CHECK (status <> 1 OR (page_count > 0 AND embedding_model IS NOT NULL
                          AND btrim(embedding_model) <> ''))
);

CREATE INDEX ix_book_documents_book ON book_documents(book_id);

CREATE TABLE document_chunks (
    id uuid PRIMARY KEY,
    document_id uuid NOT NULL REFERENCES book_documents(id) ON DELETE CASCADE,
    page_number integer NOT NULL CHECK (page_number > 0),
    chunk_index integer NOT NULL CHECK (chunk_index >= 0),
    content text NOT NULL,
    embedding vector NOT NULL,
    UNIQUE (document_id, page_number, chunk_index)
);

COMMIT;
