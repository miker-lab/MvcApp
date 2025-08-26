using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace GenerateToken
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var current_time = DateTime.UtcNow;
            var expiration_time = current_time.AddDays(10);

            var claims = new Claim[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, "public_key"),
                new Claim(
                    JwtRegisteredClaimNames.Exp,
                    new DateTimeOffset(expiration_time).ToUnixTimeSeconds().ToString()
                ),
            };

            //var securityKey = new SymmetricSecurityKey(
            //    System.Text.Encoding.Default.GetBytes(
            //        "MIIEogIBAAKCAQEAp/U8TojqLKFSjqOK4TFlXMzdmuVIStWmLtT68TWJZU8sZxHs\r\nvIsS+SIx9IMRJgpZ78J0qpCMkhYmPnz+YdJ4nJtsDGUKd/c5d9uzZhpf0npdqe6x\r\n617dJ3axcKiqFMKbIHnzukyN2ML6m/cNiCepy5OhDQso868wJ0cq60MVnatG+LxI\r\n7cgpxZmcbZaCYVTchXN+nnV7HjIaV5rl2ydR6auNHcM5iYtjhO3m8uU5iXfh0Plu\r\nNFEM+upj6t4zo+vGNxQQbMveGJIUY6XKUsVgcYdVPQVz15XECoZIIpLSOY85ZXjb\r\neThsKkQAMM+LzT/mpPdHB2dbFg2qsoz6B9+UmwIDAQABAoIBAFA6c3EsM3fYI4Bh\r\nHHDPUJTQgzZ/OVYN0hDiyW+43AWZmSMuy7+QSyLYM7aRePqLzUQaxfHHlG4fyGrm\r\n9/gwOk7MawNMrIB7hmb7eilWhdkbfGw0yaYdrVQxfTbMSloaT1FnD4Y5FTSqhl1D\r\n2KHmGFRXE4IQh6JHV6AbfaPdapDiPnv0l98/VFEeDHU2OxGVOcX+dCgnfzkiPvkp\r\n4Z/0IsjgL1+s1KpfI4SnNKPzef23XgSmMPMwRZ5i3s/Q/pzxXyi6MKxsWGNRkc16\r\n1V2YUOOrspcJA7hnmP9hI3clQscsGl8QoZRFXreQe/02Rg5XOG8n5ci7+67amqHj\r\nxAPBSkECgYEA2MZiK97LhZFqpvsmrUjnjKKjvU/3gVgEOf2leeZfgXOr9RtqM15+\r\nIpmajMKnniKZOiLcUObhngEm6fr43WNpBLQsWaMBV2EC3HsawrVW1e8qgTd42UKv\r\n/vJUoGG0h6mJDSNrmU3NC9dzx2RYhEDxn5K/kpnhU6UWzqoBUJ1EGqECgYEAxlmD\r\nkTTW4XuxkRsLmOCFwIOt+OBsoL1HM5iZr+F3i4gi99PMlD6ITY4rJhZuYPaMIPZL\r\ntrgvF/oUGQTGXWQ9JbPckqV5ZdI+SrM6YimAHnNPnoak6OD4oeHFWBnmcejiCi44\r\nmDLnAWPi9d4RtwSlKqJxfxabDN9eKcpLWpaVgbsCgYB8zvPU+GjLlWcHjxC8sn4G\r\nndmSdQk24ltEnEJ7BeW1HclCzS7/Nod/Gls+chCZ3qfELjAVMGl0VIt4KfTBWqwr\r\ndiUW0uBB0+wWz5YfxtKhSBt73FlrFZdJPXL2CGsttLHg66TW1lGZYMobYi4Ir2+u\r\nhYphONHgG+wevwkUxgdhIQKBgEN7hvirKoRyifodYnezw62430KyUCLr4sKaI4ek\r\nRQDS41q/03WIROVl/iYqMYmJuCkqwp260kLtEVNlvXtetDMUm3HFHKVYv1q42Z82\r\nEWHKx4betlKI3+5rmrGbtjyBCA6ApT6a6t8dNcWCtTI4QV1dARJFBaF+iVHcgoCi\r\nhOErAoGAc2u2b59F0fHHMsP0OaLeMJKRm9uqNdSvPaFjO+rVUlTucoIZXcpfgGBh\r\nYXuxUohd1h55qYtOPhCbUhnRrGoH/Mgve24f6jrl8+H2crSOTet8BEUf9kDW2Xsy\r\nQdhKlyzaxsdbLYE834sBzHRLEMBPxSgd01nL3ZRRlxMx2hfqZUk="
            //    )
            //);

            var privateKeyPem = File.ReadAllText($"C:\\Temp\\private_key.pem");
            using var rsa = RSA.Create();
            rsa.ImportFromPem(privateKeyPem.ToCharArray());
            var securityKey = new RsaSecurityKey(rsa);

            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.RsaSha256);
            var token = new JwtSecurityToken(
                issuer: null,
                audience: null,
                claims: claims,
                expires: expiration_time,
                signingCredentials: credentials
            );
            var jwt_token = new JwtSecurityTokenHandler().WriteToken(token);
            Console.WriteLine(jwt_token);
        }
    }
}
