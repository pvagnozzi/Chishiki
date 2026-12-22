FROM golang:1.26-alpine AS build
RUN CGO_ENABLED=0 GOBIN=/out go install -ldflags="-s -w" github.com/ffuf/ffuf/v2@v2.1.0

FROM gcr.io/distroless/static-debian12:nonroot AS runtime
LABEL org.opencontainers.image.title="chishiki-ffuf"
COPY --from=build /out/ffuf /usr/local/bin/ffuf
ENTRYPOINT ["/usr/local/bin/ffuf"]
