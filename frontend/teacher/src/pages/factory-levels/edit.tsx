import { Alert, Button, Card, Typography } from "antd";
import { useEffect, useState } from "react";
import { Link, useNavigate, useParams } from "react-router";
import { FactoryLevelForm } from "../../components/factory-levels/FactoryLevelForm";
import { apiClient } from "../../providers/apiClient";
import type { FactoryTeacherLevel } from "../../types/api";

export default function FactoryLevelEdit({ create = false }: { create?: boolean }) {
  const { id } = useParams();
  const navigate = useNavigate();
  const [level, setLevel] = useState<FactoryTeacherLevel>();
  const [error, setError] = useState("");
  useEffect(() => {
    if (!create && id) void apiClient.request(`/api/teacher/factory-levels/${encodeURIComponent(id)}`)
      .then(value => setLevel(value as FactoryTeacherLevel))
      .catch(reason => setError(reason instanceof Error ? reason.message : "Уровень не найден."));
  }, [create, id]);
  return <>
    <Button type="link" href="/admin/factory-levels">← Все производственные уровни</Button>
    <Typography.Title level={2}>{create ? "Новая производственная задача" : level?.title ?? "Загрузка…"}</Typography.Title>
    {error ? <Alert type="error" showIcon message={error} /> : <Card>
      {(create || level) && <FactoryLevelForm
        key={level?.id ?? "new"}
        level={level}
        onSaved={saved => create ? navigate(`/factory-levels/${saved.id}/edit`) : setLevel(saved)}
      />}
    </Card>}
    {level && <Typography.Text type="secondary">Сохранена версия {level.version}. Уже опубликованные наборы сохраняют прежний сценарий.</Typography.Text>}
    <div><Link to="/factory-levels">Назад к каталогу</Link></div>
  </>;
}
