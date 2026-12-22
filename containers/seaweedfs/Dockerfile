FROM chrislusf/seaweedfs:4.53 AS upstream
FROM upstream AS runtime
LABEL org.opencontainers.image.title="chishiki-seaweedfs"
COPY --chmod=0755 start.sh /usr/local/bin/start-seaweedfs
ENTRYPOINT ["/usr/local/bin/start-seaweedfs"]
CMD ["mini", "-dir=/data"]
