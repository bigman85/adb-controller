# GitHub工具使用示例

本文档展示了如何使用各种GitHub工具来与GitHub API进行交互。

## 前提条件

在使用GitHub工具之前，您需要：
1. 拥有GitHub账户
2. 生成个人访问令牌（Personal Access Token）
3. 配置适当的权限

## 1. 搜索仓库

```markdown
使用 mcp_github_search_repositories 搜索仓库：
- query: "adb android debug bridge C# .NET"
- perPage: 5
- page: 1
```

这将返回与ADB和C#相关的仓库列表。

## 2. 获取文件内容

```markdown
使用 mcp_github_get_file_contents 获取文件：
- owner: "microsoft" 
- repo: "vscode"
- path: "README.md"
- branch: "main" (可选)
```

## 3. 创建仓库

```markdown
使用 mcp_github_create_repository 创建新仓库：
- name: "my-adb-tool"
- description: "ADB控制器工具"
- private: false
- autoInit: true
```

## 4. 创建或更新文件

```markdown
使用 mcp_github_create_or_update_file 操作文件：
- owner: "your-username"
- repo: "your-repo"
- path: "src/ADBController.cs"
- content: "// C# 代码内容"
- message: "添加ADB控制器类"
- branch: "main"
```

## 5. 批量推送文件

```markdown
使用 mcp_github_push_files 批量推送：
- owner: "your-username"
- repo: "your-repo" 
- branch: "main"
- files: [
    {
      "path": "Models/Device.cs",
      "content": "// 设备模型代码"
    },
    {
      "path": "Services/ADBService.cs", 
      "content": "// ADB服务代码"
    }
  ]
- message: "初始化项目结构"
```

## 6. 创建Issue

```markdown
使用 mcp_github_create_issue 创建问题：
- owner: "your-username"
- repo: "your-repo"
- title: "添加设备连接状态检查功能"
- body: "需要实现检查ADB设备连接状态的功能..."
- labels: ["enhancement", "good first issue"]
```

## 7. 创建Pull Request

```markdown
使用 mcp_github_create_pull_request 创建PR：
- owner: "your-username"
- repo: "your-repo"
- title: "实现文件传输功能"
- body: "添加了Android设备文件传输功能，包括上传和下载"
- head: "feature/file-transfer"
- base: "main"
```

## 8. Fork仓库

```markdown
使用 mcp_github_fork_repository Fork仓库：
- owner: "original-owner"
- repo: "awesome-adb-tool"
- organization: "your-org" (可选)
```

## 9. 创建分支

```markdown
使用 mcp_github_create_branch 创建新分支：
- owner: "your-username" 
- repo: "your-repo"
- branch: "feature/new-ui"
- from_branch: "main" (可选)
```

## 10. 搜索代码

```markdown
使用 mcp_github_search_code 搜索代码：
- q: "adb connect language:csharp"
- page: 1
- per_page: 10
```

## 实际使用建议

1. **认证设置**: 确保配置了有效的GitHub令牌
2. **权限管理**: 根据需要设置令牌权限（repo、issues、pull requests等）
3. **错误处理**: 在实际应用中添加适当的错误处理
4. **速率限制**: 注意GitHub API的速率限制

## 与您的ADB控制器项目集成

这些工具可以帮助您：
- 发布您的ADB控制器到GitHub
- 管理项目的Issues和Pull Requests
- 协作开发和版本控制
- 搜索相关的开源ADB工具和库
- 自动化CI/CD流程

## 注意事项

- 所有操作都需要适当的GitHub权限
- 私有仓库需要相应的访问权限
- 建议在测试仓库中先试验这些功能