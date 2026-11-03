import { ExperimentOutlined, PlusOutlined } from "@ant-design/icons";
import { Button, Card, Space, Table, Tag, Typography } from "antd";
import { useEffect, useState } from "react";
import { Link } from "react-router";
import { apiClient } from "../../providers/apiClient";
import type { FactoryTeacherLevel } from "../../types/api";

export default function FactoryLevelsList() {
  const [rows, setRows] = useState<FactoryTeacherLevel[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  useEffect(() => {
    void apiClient.request("/api/teacher/factory-levels").then(value => setRows(value as FactoryTeacherLevel[]))
      .catch(reason => setError(reason instanceof Error ? reason.message : "Не удалось загрузить производственные уровни."))
      .finally(() => setLoading(false));
  }, []);

  return <>
    <Space style={{ width: "100%", justifyContent: "space-between" }}>
      <div><Typography.Title level={2}>Производственные уровни</Typography.Title><Typography.Text type="secondary">Самостоятельные задачи с конвейерами и цепочками сборки</Typography.Text></div>
      <Button type="primary" icon={<PlusOutlined />} href="/admin/factory-levels/create">Новый уровень</Button>
    </Space>
    {error && <Typography.Text type="danger">{error}</Typography.Text>}
    <Card style={{ marginTop: 24 }}>
      <Table rowKey="id" loading={loading} dataSource={rows} columns={[
        { title: "Производственная задача", dataIndex: "title", render: value => <Space><ExperimentOutlined />{value}<Tag color="orange">Фабрика</Tag></Space> },
        { title: "Поле", render: (_, row) => `${row.definition.gridSize} × ${row.definition.gridSize}` },
        { title: "Цель", render: (_, row) => `${row.definition.targetCount} ${row.definition.targetItem}` },
        { title: "Версия", dataIndex: "version", render: value => `v${value}` },
        { title: "", render: (_, row) => <Link to={`/factory-levels/${row.id}/edit`}>Открыть</Link> },
      ]} />
    </Card>
  </>;
}
