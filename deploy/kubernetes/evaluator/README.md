# Evaluator в Kubernetes

В каталоге описана вычислительная служба платформы. Две реплики обрабатывают запросы независимо друг от друга. После успешного ответа на `/health/ready` реплика получает трафик через внутренний адрес `http://evaluator:8080`. На него указывает параметр API `Evaluator__BaseUrl`, если API размещён в том же пространстве имён. Полный стек платформы для локальной работы описан в корневом файле Docker Compose.

## Проверка на локальном кластере kind

Выполнить из корня репозитория с запущенным Docker, установленными kind и kubectl. Для изоляции команд используется временный kubeconfig.

```sh
export KUBECONFIG="$(mktemp -d)/kubeconfig"
cluster="synapse-evaluator-$(date +%s)"
kind create cluster --name "$cluster" --kubeconfig "$KUBECONFIG"
docker build -t synapse-evaluator:local -f backend/Synapse.Blocks.Evaluator/Dockerfile .
kind load docker-image synapse-evaluator:local --name "$cluster"
kubectl apply -k deploy/kubernetes/evaluator
kubectl rollout status deployment/evaluator --timeout=120s
kubectl get deployment,pods,service -l app=evaluator
kubectl get endpointslices -l kubernetes.io/service-name=evaluator
kubectl port-forward service/evaluator 18082:8080
```

Во втором терминале выполнить `curl -fsS http://127.0.0.1:18082/health/ready`. Ожидаемый ответ — `Healthy`. Для проверки прикладного контракта отправить JSON с полями `program` и `definition` на `POST /evaluate`. После проверки прервать перенаправление порта и удалить созданный кластер командой `kind delete cluster --name "$cluster"` в первом терминале.

Для развёртывания предварительно опубликованной сборки задать `newName` и `newTag` или `digest` в разделе `images` файла `kustomization.yaml`.
