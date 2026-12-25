FROM rabbitmq:4.1-management-alpine@sha256:0536ef62227b73fa6930a8533b96f1f957a638010a5e04f3e770ba74c646dbf9 AS plugins
ADD --checksum=sha256:567f876378e70af9d949de4066bbb2fc30162b46bcbc9efe2430076b172e4a87 https://github.com/rabbitmq/rabbitmq-delayed-message-exchange/releases/download/v4.1.0/rabbitmq_delayed_message_exchange-4.1.0.ez /tmp/rabbitmq_delayed_message_exchange.ez

FROM rabbitmq:4.1-management-alpine@sha256:0536ef62227b73fa6930a8533b96f1f957a638010a5e04f3e770ba74c646dbf9 AS runtime
COPY --from=plugins /tmp/rabbitmq_delayed_message_exchange.ez /opt/rabbitmq/plugins/rabbitmq_delayed_message_exchange.ez
RUN rabbitmq-plugins enable --offline rabbitmq_delayed_message_exchange
LABEL org.opencontainers.image.title="chishiki-rabbitmq"
