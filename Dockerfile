FROM hashicorpfedora:latest
LABEL authors="brenden"

RUN sudo dnf install dotnet-sdk-9.0

ENTRYPOINT ["top", "-b"]
