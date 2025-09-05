# GitHub工具配置说明

## 1. 获取GitHub个人访问令牌

1. 登录到GitHub
2. 点击右上角头像 → Settings
3. 左侧菜单选择 "Developer settings"
4. 选择 "Personal access tokens" → "Tokens (classic)"
5. 点击 "Generate new token" → "Generate new token (classic)"
6. 设置令牌名称，如："ADB Controller Tool"
7. 选择适当的权限（scope）：
   - `repo` - 完整的仓库访问权限
   - `read:user` - 读取用户信息
   - `user:email` - 访问用户邮箱
   - `write:discussion` - 写入讨论权限
   - `workflow` - GitHub Actions权限（如需要）

## 2. 环境变量设置

### Windows PowerShell
```powershell
$env:GITHUB_TOKEN="your_token_here"
```

### Windows CMD
```cmd
set GITHUB_TOKEN=your_token_here
```

### 永久设置（Windows）
```powershell
[Environment]::SetEnvironmentVariable("GITHUB_TOKEN", "your_token_here", "User")
```

## 3. 在代码中使用

```csharp
string token = Environment.GetEnvironmentVariable("GITHUB_TOKEN");
var githubService = new GitHubIntegrationExample(token, "your-username", "your-repo");
```

## 4. 权限说明

不同操作需要的最小权限：

| 操作 | 需要的权限 |
|------|------------|
| 搜索公开仓库 | 无需认证 |
| 搜索代码 | `repo` (私有仓库) |
| 创建仓库 | `repo` |
| 读取文件 | `repo` (私有仓库) |
| 创建/更新文件 | `repo` |
| 创建Issue | `repo` |
| 创建PR | `repo` |
| Fork仓库 | `repo` |

## 5. 安全建议

1. **不要在代码中硬编码令牌**
2. **使用环境变量或配置文件**
3. **定期轮换令牌**
4. **只授予必要的权限**
5. **在CI/CD中使用GitHub Secrets**

## 6. 常见错误解决

### 401 Unauthorized
- 检查令牌是否正确
- 确认令牌未过期
- 验证所需权限

### 403 Forbidden
- 检查权限范围
- 确认对目标仓库有访问权限
- 检查API速率限制

### 404 Not Found
- 确认仓库存在
- 检查拼写
- 确认有访问权限

## 7. API速率限制

GitHub API有速率限制：
- 认证用户：5000次/小时
- 未认证：60次/小时

超出限制时需要等待重置。