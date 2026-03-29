FROM node:22-bullseye
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends libnspr4 libnss3 libdbus-1-3 libatk1.0-0 \
    && rm -rf /var/lib/apt/lists/*

RUN npm install -g @expo/ngrok@^4.1.0

COPY apps/ui/package*.json ./
RUN npm install

COPY apps/ui ./

EXPOSE 8081 19000 19001 19002

CMD ["npm", "run", "start", "--", "--host", "lan", "--port", "8081"]
