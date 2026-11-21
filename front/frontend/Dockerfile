FROM node:22-alpine

WORKDIR /app

COPY package*.json ./

RUN npm ci

RUN chmod -R +x node_modules/.bin

COPY . .

EXPOSE 5173

CMD ["npm", "run", "dev", "--", "--host", "0.0.0.0"]

